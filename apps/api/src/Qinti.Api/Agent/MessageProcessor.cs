using Microsoft.EntityFrameworkCore;
using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Channels;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Api.Agent;

// Steps 3 to 7 of docs/architecture.md 5 for the oldest pending message of a conversation, in the scope of its business.
// The answer is worked out first, outside any transaction, because the model can take a minute on a CPU; then a short
// serializable transaction saves the answer, the draft and the calls at once. A member of the team never reaches the
// model: MemberDesk answers them inside that transaction.
internal sealed partial class MessageProcessor(
    AppDbContext db,
    CustomerAgent agent,
    OrderDesk desk,
    MemberDesk members,
    IEnumerable<IMessageChannel> channels,
    TimeProvider clock,
    ILogger<MessageProcessor> logger)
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
        Answer answer;
        if (givesUp)
        {
            answer = new Answer(MessageStatus.Failed, Writer.Unknown, CustomerTurn.Say(await ApologyToAsync(next, ct)));
        }
        else
        {
            await CountTheAttemptBeforeAnsweringAsync(next, ct);
            answer = await DecideAsync(next, ct);
        }

        Result<Delivery> delivery = await SerializableTransaction.RunRetryingConflictsAsync(db, () => SaveAsync(next.Id, answer, ct), ct);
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

    // Hito 3's fixed greeting goes first, to a customer's first message (decision 13); a greeting alone needs nothing else.
    private async Task<Answer> DecideAsync(Message message, CancellationToken ct)
    {
        Conversation conversation = await db.Conversations.AsNoTracking().SingleAsync(c => c.Id == message.ConversationId, ct);
        if (await IsMemberAsync(conversation.Phone, ct))
        {
            return new Answer(MessageStatus.Processed, Writer.Member, CustomerTurn.Silent);
        }

        if (!await IsTheFirstOneAnsweredAsync(message, ct))
        {
            return Customer(await agent.AnswerAsync(conversation, message, ct));
        }

        string greetingText = await db.Tenants.Select(t => t.GreetingText).SingleAsync(ct);
        var greeting = OutboundMessage.TextOnly(conversation.Phone, greetingText, clock.GetUtcNow());
        if (Spanish.IsGreetingOnly(message.Body ?? ""))
        {
            return Customer(CustomerTurn.Say(greeting));
        }

        CustomerTurn turn = await agent.AnswerAsync(conversation, message, ct);
        return Customer(turn with { Replies = [greeting, .. turn.Replies] });
    }

    private async Task<OutboundMessage> ApologyToAsync(Message message, CancellationToken ct)
    {
        string phone = await db.Conversations.Where(c => c.Id == message.ConversationId).Select(c => c.Phone).SingleAsync(ct);
        return OutboundMessage.TextOnly(phone, Apology, clock.GetUtcNow());
    }

    private async Task<Result<Delivery>> SaveAsync(Guid messageId, Answer answer, CancellationToken ct)
    {
        Message message = (await db.Messages.FindAsync([messageId], ct))!;
        Conversation conversation = await db.Conversations.Include(c => c.Channel).SingleAsync(c => c.Id == message.ConversationId, ct);
        message.Status = answer.Status;
        IReadOnlyList<OutboundMessage> replies = answer.Writer == Writer.Member
            ? await members.AnswerAsync(conversation, message, ct)
            : await SaveTurnAsync(answer, conversation, message, ct);
        message.Media = null;
        await AddToTheirChatsAsync(conversation, replies, ct);
        await db.SaveChangesAsync(ct);
        return new Delivery(conversation.Channel, replies);
    }

    private async Task<IReadOnlyList<OutboundMessage>> SaveTurnAsync(Answer answer, Conversation conversation, Message message, CancellationToken ct)
    {
        if (answer.Writer == Writer.Customer)
        {
            conversation.CustomerId ??= await FindOrAddCustomerAsync(conversation.Phone, ct);
        }

        CustomerTurn turn = answer.Turn.Step is { } step ? answer.Turn.Then(await desk.RunAsync(step, conversation, message, ct)) : answer.Turn;
        conversation.Draft = turn.Draft ?? conversation.Draft;
        db.ToolCalls.AddRange(turn.ToolCalls.Select(call => call.ToEntity(conversation.Id, message.Id)));
        db.ModelCalls.AddRange(turn.ModelCalls.Select(call => call.ToEntity(conversation.Id, message.Id)));
        return turn.Replies;
    }

    // Each reply goes to the chat of the number that receives it, on the channel of the message answered: the comanda
    // to the cashier's, the notice to the customer's. The code chose that number, never the model (docs/security.md 5).
    private async Task AddToTheirChatsAsync(Conversation answered, IReadOnlyList<OutboundMessage> replies, CancellationToken ct)
    {
        string[] others = [.. replies.Select(reply => reply.To).Where(to => to != answered.Phone).Distinct()];
        Dictionary<string, Conversation> chats = others.Length > 0
            ? await db.Conversations.FindOrStartAsync(answered.ChannelId, others, ct)
            : new(StringComparer.Ordinal);
        chats[answered.Phone] = answered;
        DateTimeOffset now = clock.GetUtcNow();
        foreach (OutboundMessage reply in replies)
        {
            Conversation chat = chats[reply.To];
            chat.LastActivityAt = now;
            db.Messages.Add(Message.Outbound(chat.Id, reply));
        }
    }

    private static Answer Customer(CustomerTurn turn) => new(MessageStatus.Processed, Writer.Customer, turn);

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

    [LoggerMessage(Level = LogLevel.Warning, Message = "Message {MessageId} of conversation {ConversationId} failed {Attempts} times: it stays FAILED and the person is asked to repeat it")]
    private static partial void LogGaveUp(ILogger logger, Guid messageId, Guid conversationId, int attempts);

    // Who wrote: a customer, a member of the team, or someone the agent gave up on before knowing.
    private enum Writer { Unknown, Customer, Member }

    // What answering one message decided, before anything is saved.
    private sealed record Answer(MessageStatus Status, Writer Writer, CustomerTurn Turn);

    private sealed record Delivery(Channel Channel, IReadOnlyList<OutboundMessage> Replies);
}
