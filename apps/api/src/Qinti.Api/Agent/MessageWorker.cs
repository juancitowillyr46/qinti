using Qinti.Api.Infrastructure.Database;
using Qinti.Api.Infrastructure.Tenancy;

namespace Qinti.Api.Agent;

// Step 3 of docs/architecture.md 5: answers in the background, one message at a time per conversation and in order.
// The order is kept in memory, enough for the single instance of the v0.1. After a restart it recovers what was pending.
internal sealed partial class MessageWorker(IServiceScopeFactory scopes, ILogger<MessageWorker> logger) : IHostedService, IDisposable
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan RecoveryRetryDelay = TimeSpan.FromSeconds(5);

    private readonly Lock _lock = new();
    private readonly Dictionary<Guid, ConversationRun> _runs = [];
    private readonly CancellationTokenSource _stopping = new();
    private Task _recovery = Task.CompletedTask;

    public void Signal(Guid tenantId, Guid conversationId)
    {
        lock (_lock)
        {
            if (_stopping.IsCancellationRequested)
            {
                return;
            }

            if (_runs.TryGetValue(conversationId, out ConversationRun? running))
            {
                running.SignaledAgain = true;
                return;
            }

            var run = new ConversationRun();
            _runs[conversationId] = run;
            run.Task = Task.Run(() => RunAsync(tenantId, conversationId, run));
        }
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _recovery = Task.Run(RecoverAsync, CancellationToken.None);
        return Task.CompletedTask;
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        Task[] running;
        lock (_lock)
        {
            _stopping.Cancel();
            running = [_recovery, .. _runs.Values.Select(run => run.Task)];
        }

        await Task.WhenAll(running).WaitAsync(cancellationToken);
    }

    public void Dispose() => _stopping.Dispose();

    private async Task RunAsync(Guid tenantId, Guid conversationId, ConversationRun run)
    {
        while (true)
        {
            await AnswerPendingAsync(tenantId, conversationId);
            lock (_lock)
            {
                if (!run.SignaledAgain || _stopping.IsCancellationRequested)
                {
                    _runs.Remove(conversationId);
                    return;
                }

                run.SignaledAgain = false;
            }
        }
    }

    private async Task AnswerPendingAsync(Guid tenantId, Guid conversationId)
    {
        CancellationToken stopping = _stopping.Token;
        while (!stopping.IsCancellationRequested)
        {
            try
            {
                await using AsyncServiceScope scope = scopes.OpenTenantScope(tenantId);
                if (!await scope.ServiceProvider.GetRequiredService<MessageProcessor>().AnswerNextAsync(conversationId, stopping))
                {
                    return;
                }
            }
            catch (Exception ex)
            {
                if (stopping.IsCancellationRequested)
                {
                    return;
                }

                LogAnswerFailed(logger, ex, conversationId, tenantId);
                await Task.Delay(RetryDelay, stopping).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }
        }
    }

    private async Task RecoverAsync()
    {
        CancellationToken stopping = _stopping.Token;
        while (!stopping.IsCancellationRequested)
        {
            try
            {
                await using AsyncServiceScope scope = scopes.CreateAsyncScope();
                AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                foreach (PendingConversation pending in await db.ListPendingConversationsAsync(stopping))
                {
                    Signal(pending.TenantId, pending.ConversationId);
                }

                return;
            }
            catch (Exception ex)
            {
                if (stopping.IsCancellationRequested)
                {
                    return;
                }

                LogRecoveryFailed(logger, ex);
                await Task.Delay(RecoveryRetryDelay, stopping).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Answering conversation {ConversationId} of business {TenantId} failed; it is retried")]
    private static partial void LogAnswerFailed(ILogger logger, Exception exception, Guid conversationId, Guid tenantId);

    [LoggerMessage(Level = LogLevel.Error, Message = "Looking for the messages left pending failed; it is retried")]
    private static partial void LogRecoveryFailed(ILogger logger, Exception exception);

    private sealed class ConversationRun
    {
        public bool SignaledAgain { get; set; }

        public Task Task { get; set; } = Task.CompletedTask;
    }
}
