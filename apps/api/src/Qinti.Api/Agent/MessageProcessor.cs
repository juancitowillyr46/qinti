using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Channels;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Api.Agent;

// Steps 3 to 7 of docs/architecture.md 5 for the oldest pending messages of a conversation, in the scope of its business.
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
    IOptions<AgentOptions> options,
    ILogger<MessageProcessor> logger)
{
    private const int MaxAttempts = 3;
    private const string Apology = "Perdone, ¿me lo repite?";

    public async Task<bool> AnswerNextAsync(Guid conversationId, CancellationToken ct)
    {
        Conversation conversation = await db.Conversations.AsNoTracking().SingleAsync(c => c.Id == conversationId, ct);
        Writer writer = await IsMemberAsync(conversation.Phone, ct) ? Writer.Member : Writer.Customer;
        List<Message> turn = await NextTurnAsync(conversationId, writer, ct);
        if (turn.Count == 0)
        {
            return false;
        }

        Message asked = AsOneMessage(turn);
        int attempts = turn.Max(m => m.Attempts);
        bool givesUp = attempts >= MaxAttempts;
        Answer answer;
        if (givesUp)
        {
            answer = new Answer(MessageStatus.Failed, Writer.Unknown, CustomerTurn.Say(OutboundMessage.TextOnly(conversation.Phone, Apology, clock.GetUtcNow())));
        }
        else
        {
            await CountTheAttemptBeforeAnsweringAsync(turn, ct);
            answer = await DecideAsync(conversation, writer, asked, ct);
        }

        Guid[] turnIds = [.. turn.Select(m => m.Id)];
        Result<List<Delivery>> deliveries = await SerializableTransaction.RunRetryingConflictsAsync(db, () => SaveAsync(asked, turnIds, answer, ct), ct);
        if (givesUp)
        {
            LogGaveUp(logger, asked.Id, conversationId, attempts);
        }

        await DeliverAsync(deliveries.Value, ct);
        return true;
    }

    // A customer's texts in a row get one answer, once they stop writing for a few seconds: "un almuerzo", "con pollo"
    // and "a domicilio" are one message for the agent (founder, 2026-12-25). A button, a photo or a member of the team
    // is answered at once, one message at a time.
    private async Task<List<Message>> NextTurnAsync(Guid conversationId, Writer writer, CancellationToken ct)
    {
        var waitForMore = TimeSpan.FromSeconds(options.Value.WaitForMoreSeconds);
        while (true)
        {
            List<PendingMessage> pending = await db.Messages
                .Where(m => m.ConversationId == conversationId && m.Direction == MessageDirection.In && m.Status == MessageStatus.Pending)
                .OrderBy(m => m.CreatedAt).ThenBy(m => m.Id)
                .Select(m => new PendingMessage(m.Id, m.Kind, m.CreatedAt))
                .ToListAsync(ct);
            if (pending.Count == 0)
            {
                return [];
            }

            PendingMessage[] texts = writer == Writer.Customer ? [.. pending.TakeWhile(m => m.Kind == MessageKind.Text)] : [];
            if (texts.Length == 0)
            {
                return await LoadAsync([pending[0].Id], ct);
            }

            bool somethingElseFollows = texts.Length < pending.Count;
            TimeSpan stillWriting = texts[^1].CreatedAt + waitForMore - clock.GetUtcNow();
            if (somethingElseFollows || stillWriting <= TimeSpan.Zero)
            {
                return await LoadAsync([.. texts.Select(m => m.Id)], ct);
            }

            await Task.Delay(stillWriting, clock, ct);
        }
    }

    private Task<List<Message>> LoadAsync(Guid[] ids, CancellationToken ct) =>
        db.Messages.Where(m => ids.Contains(m.Id)).OrderBy(m => m.CreatedAt).ThenBy(m => m.Id).ToListAsync(ct);

    // The agent reads a customer's texts in a row as one; what it saves points to the last of them. The joined message
    // is never tracked: the messages themselves are saved in SaveAsync.
    private static Message AsOneMessage(List<Message> turn) => turn.Count == 1 ? turn[0] : new Message
    {
        Id = turn[^1].Id,
        ConversationId = turn[^1].ConversationId,
        Direction = MessageDirection.In,
        Kind = MessageKind.Text,
        Body = string.Join('\n', turn.Select(m => m.Body)),
        Status = MessageStatus.Pending,
        CreatedAt = turn[^1].CreatedAt,
    };

    private async Task CountTheAttemptBeforeAnsweringAsync(List<Message> turn, CancellationToken ct)
    {
        foreach (Message message in turn)
        {
            message.Attempts++;
        }

        await db.SaveChangesAsync(ct);
    }

    // Hito 3's fixed greeting goes first, to a customer's first message (decision 13); a greeting alone needs nothing else.
    private async Task<Answer> DecideAsync(Conversation conversation, Writer writer, Message message, CancellationToken ct)
    {
        if (writer == Writer.Member)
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

    private async Task<Result<List<Delivery>>> SaveAsync(Message asked, Guid[] turnIds, Answer answer, CancellationToken ct)
    {
        List<Message> turn = await db.Messages.Where(m => turnIds.Contains(m.Id)).ToListAsync(ct);
        Conversation conversation = await db.Conversations.Include(c => c.Channel).SingleAsync(c => c.Id == asked.ConversationId, ct);
        IReadOnlyList<OutboundMessage> replies = answer.Writer == Writer.Member
            ? await members.AnswerAsync(conversation, asked, ct)
            : await SaveTurnAsync(answer, conversation, asked, ct);
        foreach (Message message in turn)
        {
            message.Status = answer.Status;
            message.Media = null;
        }

        List<Delivery> deliveries = await AddToTheirChatsAsync(conversation, replies, ct);
        await db.SaveChangesAsync(ct);
        return deliveries;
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

    // Each reply goes to the chat of the number that receives it, on the channel where that number last wrote: the
    // comanda to the cashier's, the notice to the customer's. The code chose that number, never the model (docs/security.md 5).
    private async Task<List<Delivery>> AddToTheirChatsAsync(Conversation answered, IReadOnlyList<OutboundMessage> replies, CancellationToken ct)
    {
        string[] others = [.. replies.Select(reply => reply.To).Where(to => to != answered.Phone).Distinct()];
        Dictionary<string, Conversation> chats = others.Length > 0
            ? await db.Conversations.FindWhereTheyLastWroteAsync(answered.Channel, others, ct)
            : new(StringComparer.Ordinal);
        chats[answered.Phone] = answered;
        DateTimeOffset now = clock.GetUtcNow();
        List<Delivery> deliveries = new(replies.Count);
        foreach (OutboundMessage reply in replies)
        {
            Conversation chat = chats[reply.To];
            chat.LastActivityAt = now;
            db.Messages.Add(Message.Outbound(chat.Id, reply));
            deliveries.Add(new Delivery(chat.Channel, reply));
        }

        return deliveries;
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

    // After the answer is saved: a message its channel could not deliver stays FAILED, to be reviewed (docs/security.md 3, step 17).
    private async Task DeliverAsync(List<Delivery> deliveries, CancellationToken ct)
    {
        foreach (Delivery delivery in deliveries)
        {
            IMessageChannel channel = channels.Single(c => c.Kind == delivery.Channel.Kind);
            if (!await channel.SendAsync(delivery.Channel, delivery.Reply, ct))
            {
                await MarkFailedAsync(delivery.Reply.Id, ct);
            }
        }
    }

    private async Task MarkFailedAsync(Guid messageId, CancellationToken ct) =>
        await db.Messages.Where(m => m.Id == messageId).ExecuteUpdateAsync(
            message => message.SetProperty(m => m.Status, MessageStatus.Failed).SetProperty(m => m.UpdatedAt, clock.GetUtcNow()),
            ct);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Message {MessageId} of conversation {ConversationId} failed {Attempts} times: it stays FAILED and the person is asked to repeat it")]
    private static partial void LogGaveUp(ILogger logger, Guid messageId, Guid conversationId, int attempts);

    // Who wrote: a customer, a member of the team, or someone the agent gave up on.
    private enum Writer { Unknown, Customer, Member }

    private sealed record PendingMessage(Guid Id, MessageKind Kind, DateTimeOffset CreatedAt);

    // What answering a turn decided, before anything is saved.
    private sealed record Answer(MessageStatus Status, Writer Writer, CustomerTurn Turn);

    private sealed record Delivery(Channel Channel, OutboundMessage Reply);
}
