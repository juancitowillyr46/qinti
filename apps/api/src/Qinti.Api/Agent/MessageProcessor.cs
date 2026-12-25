using Microsoft.EntityFrameworkCore;
using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Channels;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Api.Agent;

// Steps 3 to 7 of docs/architecture.md 5 for the oldest pending message of a conversation, in the scope of its business.
internal sealed partial class MessageProcessor(
    AppDbContext db, IEnumerable<IMessageChannel> channels, TimeProvider clock, ILogger<MessageProcessor> logger)
{
    private const int MaxAttempts = 3;
    private const string Apology = "Perdone, ¿me lo repite?";

    public async Task<bool> AnswerNextAsync(Guid conversationId, CancellationToken ct)
    {
        Message? next = await db.Messages
            .Where(m => m.ConversationId == conversationId && m.Direction == MessageDirection.In && m.Status == MessageStatus.Pending)
            .OrderBy(m => m.CreatedAt).ThenBy(m => m.Id)
            .FirstOrDefaultAsync(ct);
        if (next is null)
        {
            return false;
        }

        bool givesUp = next.Attempts >= MaxAttempts;
        if (!givesUp)
        {
            await CountTheAttemptBeforeAnsweringAsync(next, ct);
        }

        Result<Delivery> delivery = await SerializableTransaction.RunRetryingConflictsAsync(db, () => CloseAsync(next.Id, givesUp, ct), ct);
        if (givesUp)
        {
            LogGaveUp(logger, next.Id, conversationId, next.Attempts);
        }

        await DeliverAsync(delivery.Value, ct);
        return true;
    }

    private async Task CountTheAttemptBeforeAnsweringAsync(Message message, CancellationToken ct)
    {
        message.Attempts++;
        await db.SaveChangesAsync(ct);
    }

    private async Task<Result<Delivery>> CloseAsync(Guid messageId, bool givesUp, CancellationToken ct)
    {
        Message message = (await db.Messages.FindAsync([messageId], ct))!;
        Conversation conversation = await db.Conversations.Include(c => c.Channel).SingleAsync(c => c.Id == message.ConversationId, ct);
        DateTimeOffset now = clock.GetUtcNow();
        IReadOnlyList<OutboundMessage> replies;
        if (givesUp)
        {
            message.Status = MessageStatus.Failed;
            replies = [TextTo(conversation.Phone, Apology, now)];
        }
        else
        {
            replies = await AnswerAsync(conversation, message, now, ct);
            message.Status = MessageStatus.Processed;
        }

        db.Messages.AddRange(replies.Select(reply => Message.Outbound(conversation.Id, reply)));
        if (replies.Count > 0)
        {
            conversation.LastActivityAt = now;
        }

        await db.SaveChangesAsync(ct);
        return new Delivery(conversation.Channel, replies);
    }

    // Hito 3 answers only with the business's fixed greeting (decision 13), to a customer's first message.
    private async Task<IReadOnlyList<OutboundMessage>> AnswerAsync(Conversation conversation, Message message, DateTimeOffset now, CancellationToken ct)
    {
        if (await IsMemberAsync(conversation.Phone, ct))
        {
            return []; // TODO PLAN.md hito 7: the functions of the cashier, the courier and the owner
        }

        conversation.CustomerId ??= await FindOrAddCustomerAsync(conversation.Phone, ct);
        if (!await IsTheFirstOneAnsweredAsync(message, ct))
        {
            return []; // TODO PLAN.md hito 4: the agent answers the customer
        }

        string greeting = await db.Tenants.Select(t => t.GreetingText).SingleAsync(ct);
        return [TextTo(conversation.Phone, greeting, now)];
    }

    private Task<bool> IsMemberAsync(string phone, CancellationToken ct) =>
        db.TenantMembers.ActiveWithARole().AnyAsync(m => m.Phone == phone, ct);

    private async Task<Guid> FindOrAddCustomerAsync(string phone, CancellationToken ct) =>
        await db.Customers.Where(c => c.Phone == phone).Select(c => (Guid?)c.Id).SingleOrDefaultAsync(ct)
            ?? db.Customers.Add(new Customer { Phone = phone }).Entity.Id;

    private async Task<bool> IsTheFirstOneAnsweredAsync(Message message, CancellationToken ct) =>
        !await db.Messages.AnyAsync(
            m => m.ConversationId == message.ConversationId && m.Direction == MessageDirection.In && m.Id != message.Id && m.Status != MessageStatus.Pending,
            ct);

    private async Task DeliverAsync(Delivery delivery, CancellationToken ct)
    {
        if (delivery.Replies.Count == 0)
        {
            return;
        }

        IMessageChannel channel = channels.Single(c => c.Kind == delivery.Channel.Kind);
        foreach (OutboundMessage reply in delivery.Replies)
        {
            await channel.SendAsync(delivery.Channel, reply, ct);
        }
    }

    private static OutboundMessage TextTo(string phone, string text, DateTimeOffset now) =>
        new(Guid.CreateVersion7(), phone, text, Buttons: null, List: null, now);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Message {MessageId} of conversation {ConversationId} failed {Attempts} times: it stays FAILED and the person is asked to repeat it")]
    private static partial void LogGaveUp(ILogger logger, Guid messageId, Guid conversationId, int attempts);

    private sealed record Delivery(Channel Channel, IReadOnlyList<OutboundMessage> Replies);
}
