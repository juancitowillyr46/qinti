using Microsoft.EntityFrameworkCore;
using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Database;
using Qinti.Api.Infrastructure.Tenancy;

namespace Qinti.Api.Agent;

// Steps 1 and 2 of docs/architecture.md 5: the message is saved as PENDING, only once, before the entry answers.
internal sealed class Inbox(IServiceScopeFactory scopes, MessageWorker worker, TimeProvider clock)
{
    public async Task<Message> ReceiveAsync(ResolvedChannel channel, InboundMessage inbound, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(channel);
        ArgumentNullException.ThrowIfNull(inbound);
        Message message;
        await using (AsyncServiceScope scope = scopes.OpenTenantScope(channel.TenantId))
        {
            AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Result<Message> saved = await SerializableTransaction.RunRetryingConflictsAsync(db, () => SaveOnceAsync(db, channel.ChannelId, inbound, ct), ct);
            message = saved.Value;
        }

        if (message.Status == MessageStatus.Pending)
        {
            worker.Signal(channel.TenantId, message.ConversationId);
        }

        return message;
    }

    private async Task<Result<Message>> SaveOnceAsync(AppDbContext db, Guid channelId, InboundMessage inbound, CancellationToken ct)
    {
        Message? alreadySaved = await db.Messages.SingleOrDefaultAsync(m => m.ExternalId == inbound.ExternalId, ct);
        if (alreadySaved is not null)
        {
            return alreadySaved;
        }

        DateTimeOffset now = clock.GetUtcNow();
        Conversation conversation = await db.Conversations
            .SingleOrDefaultAsync(c => c.ChannelId == channelId && c.Phone == inbound.From && c.Status == ConversationStatus.Active, ct)
            ?? db.Conversations.Add(Conversation.Start(channelId, inbound.From)).Entity;
        conversation.Received(now);
        var message = Message.Inbound(conversation.Id, inbound.ExternalId, inbound.Kind, inbound.Text, inbound.ButtonId, now);
        db.Messages.Add(message);
        await db.SaveChangesAsync(ct);
        return message;
    }
}
