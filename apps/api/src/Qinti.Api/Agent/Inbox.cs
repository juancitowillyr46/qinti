using Microsoft.EntityFrameworkCore;
using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Database;
using Qinti.Api.Infrastructure.Tenancy;

namespace Qinti.Api.Agent;

internal sealed record ReceivedMessage(Guid Id, Guid ConversationId, MessageStatus Status);

// Steps 1 and 2 of docs/architecture.md 5: the message is saved as PENDING, only once, before the entry answers.
internal sealed class Inbox(IServiceScopeFactory scopes, MessageWorker worker, TimeProvider clock)
{
    public async Task<ReceivedMessage> ReceiveAsync(ResolvedChannel channel, InboundMessage inbound, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(channel);
        ArgumentNullException.ThrowIfNull(inbound);
        ReceivedMessage message;
        await using (AsyncServiceScope scope = scopes.OpenTenantScope(channel.TenantId))
        {
            AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Result<ReceivedMessage> saved = await SerializableTransaction.RunRetryingConflictsAsync(db, () => SaveOnceAsync(db, channel.ChannelId, inbound, ct), ct);
            message = saved.Value;
        }

        if (message.Status == MessageStatus.Pending)
        {
            worker.Signal(channel.TenantId, message.ConversationId);
        }

        return message;
    }

    private async Task<Result<ReceivedMessage>> SaveOnceAsync(AppDbContext db, Guid channelId, InboundMessage inbound, CancellationToken ct)
    {
        ReceivedMessage? alreadySaved = await db.Messages
            .Where(m => m.ExternalId == inbound.ExternalId)
            .Select(m => new ReceivedMessage(m.Id, m.ConversationId, m.Status))
            .SingleOrDefaultAsync(ct);
        if (alreadySaved is not null)
        {
            return alreadySaved;
        }

        DateTimeOffset now = clock.GetUtcNow();
        Conversation conversation = await db.Conversations
            .SingleOrDefaultAsync(c => c.ChannelId == channelId && c.Phone == inbound.From && c.Status == ConversationStatus.Active, ct)
            ?? db.Conversations.Add(Conversation.Start(channelId, inbound.From)).Entity;
        conversation.Received(now);
        var message = Message.Inbound(conversation.Id, inbound.ExternalId, inbound.Kind, inbound.Text, inbound.ButtonId, inbound.Media, now);
        db.Messages.Add(message);
        await db.SaveChangesAsync(ct);
        return new ReceivedMessage(message.Id, conversation.Id, message.Status);
    }
}
