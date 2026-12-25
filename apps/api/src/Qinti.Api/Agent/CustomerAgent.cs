using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Database;
using Qinti.Api.Infrastructure.Models;

namespace Qinti.Api.Agent;

// Steps 10 to 15 of docs/security.md 3 for a customer: the model reads the history, today's menu and the state of the
// order, and asks for the customer's functions; the code owns the draft, the prices and the summary (docs/architecture.md 6).
// The buttons, the images, a plain "cancele" and the questions about the status need no model: the code answers them.
internal sealed partial class CustomerAgent(
    AppDbContext db, ModelClient model, TimeProvider clock, IOptions<AgentOptions> options, ILogger<CustomerAgent> logger)
{
    private const string NotUnderstood = "Perdone, no pude completar eso. ¿Me lo dice con otras palabras?";
    private const string SummaryShown = "[El sistema mostró el resumen del pedido con los botones de pago.]";
    private const string ImageSent = "[El cliente envió una imagen.]";
    private const string AutomaticAssistant = "asistente automático";

    public async Task<CustomerTurn> AnswerAsync(Conversation conversation, Message message, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(conversation);
        ArgumentNullException.ThrowIfNull(message);
        return message.Kind switch
        {
            MessageKind.Text => await AnswerTextAsync(conversation, message, ct),
            MessageKind.ButtonReply when PaymentButtons.Tapped(message.ReadPayload().ButtonId) is { } payment => CustomerTurn.Do(new ConfirmOrder(payment)),
            MessageKind.Image => CustomerTurn.Do(new TakeReceipt()),
            _ => CustomerTurn.Silent,
        };
    }

    private async Task<CustomerTurn> AnswerTextAsync(Conversation conversation, Message message, CancellationToken ct)
    {
        Business business = await db.Tenants.ReadBusinessAsync(ct);
        CustomerTurn turn = await ReplyAsync(conversation, message, business, ct);
        return Spanish.AsksIfAPersonAnswers(message.Body!) ? SayWhoAnswers(conversation, turn, business.Name) : turn;
    }

    private async Task<CustomerTurn> ReplyAsync(Conversation conversation, Message message, Business business, CancellationToken ct)
    {
        string text = message.Body!;
        var draft = OrderDraft.Read(conversation.Draft);
        if (Spanish.IsPlainCancel(text))
        {
            return draft.Items.Count > 0
                ? CustomerTurn.Say(Reply(conversation, OrderReplies.Cancelled), draft.WithoutOrder().ToJson())
                : CustomerTurn.Do(new CancelOrder());
        }

        DateTimeOffset now = clock.GetUtcNow();
        DateOnly today = business.Today(now);
        if (draft.Items.Count == 0 && Spanish.AsksOrderStatus(text)
            && OrderReplies.Status(await db.Orders.ListTodaysOrdersAsync(conversation.Id, today, ct)) is { } status)
        {
            return CustomerTurn.Say(Reply(conversation, status));
        }

        TodaysMenu? menu = await db.FindPublishedMenuAsync(today, ct);
        if (OrderReplies.IsClosed(menu, now, out string? closed))
        {
            return CustomerTurn.Say(Reply(conversation, closed));
        }

        // docs/architecture.md 6: a plain "sí" to the summary needs no model.
        if (draft.ShownSummary is not null && Spanish.IsPlainYes(text))
        {
            IReadOnlyList<OutboundButton>? buttons = PaymentButtons.For(await db.PaymentMethods.ListEnabledKindsAsync(ct), draft.Modality!.Value);
            return CustomerTurn.Say(new OutboundMessage(Guid.CreateVersion7(), conversation.Phone, OrderReplies.ChooseHowToPay, buttons, List: null, now));
        }

        var catalog = new MenuCatalog(menu);
        History history = await HistoryAsync(message, ct);
        var turn = new CustomerTurnState(catalog, business.DeliveryFee, draft.OnMenu(catalog), $"{history.CustomerSaid} {text}", history.LastReply);
        string ordersUntil = TimeZoneInfo.ConvertTime(menu.OrdersUntil, TimeZoneInfo.FindSystemTimeZoneById(business.Timezone))
            .ToString("HH:mm", CultureInfo.InvariantCulture);
        List<ChatMessage> messages =
        [
            new(ChatRole.System, SystemPrompt.Build(business.Name, catalog, business.DeliveryFee, ordersUntil)),
            .. history.Messages,
            new(ChatRole.User, SystemPrompt.WithState(text, turn.Priced().State())),
        ];
        return await TalkAsync(conversation, message, turn, messages, ct);
    }

    // CLAUDE.md: whoever asks is told that an automatic assistant answers. The model sometimes skips the question.
    private CustomerTurn SayWhoAnswers(Conversation conversation, CustomerTurn turn, string business)
    {
        if (turn.Replies.Any(reply => reply.Text.Contains(AutomaticAssistant, StringComparison.OrdinalIgnoreCase)))
        {
            return turn;
        }

        string whoAnswers = $"Le atiende el {AutomaticAssistant} de {business}.";
        if (turn.Replies.Count == 0)
        {
            return turn with { Replies = [Reply(conversation, whoAnswers)] };
        }

        OutboundMessage first = turn.Replies[0];
        var told = new OutboundMessage(first.Id, first.To, $"{whoAnswers}\n\n{first.Text}", first.Buttons, first.List, first.CreatedAt);
        return turn with { Replies = [told, .. turn.Replies.Skip(1)] };
    }

    private async Task<CustomerTurn> TalkAsync(
        Conversation conversation, Message message, CustomerTurnState turn, List<ChatMessage> messages, CancellationToken ct)
    {
        List<ToolCallRecord> toolCalls = [];
        List<ModelCallRecord> modelCalls = [];
        bool orderChanged = false;
        bool corrected = false;
        for (int call = 0; call < options.Value.MaxModelCalls; call++)
        {
            ChatResponse response = await AskAsync(messages, modelCalls, ct);
            FunctionCallContent[] calls = [.. response.Messages.SelectMany(m => m.Contents).OfType<FunctionCallContent>()];
            if (calls.Length == 0)
            {
                string reply = response.Text.Trim();
                bool isFalse = IsFalse(reply, orderChanged, turn);
                IReadOnlyList<string> unsaved = isFalse || corrected ? [] : CustomerTools.Unsaved(message.Body!, turn, toolCalls);
                if (!isFalse && unsaved.Count == 0)
                {
                    return await FinishAsync(conversation, turn, reply, toolCalls, modelCalls, ct);
                }

                if (corrected)
                {
                    break;
                }

                corrected = true;
                LogCorrected(logger, message.Id);
                messages.Add(new ChatMessage(ChatRole.Assistant, reply));
                string state = turn.Priced().State();
                messages.Add(new ChatMessage(ChatRole.User, isFalse ? SystemPrompt.Correction(state) : SystemPrompt.Unsaved(unsaved, state)));
                continue;
            }

            // Only the calls: qwen2.5's template drops them when the message also has text.
            messages.Add(new ChatMessage(ChatRole.Assistant, [.. calls]));
            foreach (FunctionCallContent function in calls)
            {
                ToolOutcome outcome = Run(function, turn, toolCalls);
                messages.Add(new ChatMessage(ChatRole.Tool, [new FunctionResultContent(function.CallId, outcome.Text)]));
                orderChanged |= !outcome.IsError;
            }

            if (turn.Priced().HasNewSummary)
            {
                return await FinishAsync(conversation, turn, reply: null, toolCalls, modelCalls, ct);
            }
        }

        LogNotUnderstood(logger, message.Id);
        return await FinishAsync(conversation, turn, NotUnderstood, toolCalls, modelCalls, ct);
    }

    private async Task<ChatResponse> AskAsync(List<ChatMessage> messages, List<ModelCallRecord> modelCalls, CancellationToken ct)
    {
        DateTimeOffset at = clock.GetUtcNow();
        ModelAnswer answer = await model.AskAsync(messages, CustomerTools.Declarations, ct);
        UsageDetails? usage = answer.Response.Usage;
        modelCalls.Add(new ModelCallRecord(answer.Model, usage?.InputTokenCount, usage?.OutputTokenCount, answer.Elapsed, at));
        return answer.Response;
    }

    private ToolOutcome Run(FunctionCallContent function, CustomerTurnState turn, List<ToolCallRecord> toolCalls)
    {
        DateTimeOffset at = clock.GetUtcNow();
        long start = Stopwatch.GetTimestamp();
        ToolOutcome outcome = CustomerTools.Run(function, turn);
        string arguments = JsonSerializer.Serialize(function.Arguments ?? new Dictionary<string, object?>());
        toolCalls.Add(new ToolCallRecord(function.Name, arguments, JsonSerializer.Serialize(outcome.Text), outcome.IsError, Stopwatch.GetElapsedTime(start), at));
        return outcome;
    }

    // The summary ends the turn whenever the order is complete and the customer has not seen it like this yet.
    private async Task<CustomerTurn> FinishAsync(
        Conversation conversation,
        CustomerTurnState turn,
        string? reply,
        List<ToolCallRecord> toolCalls,
        List<ModelCallRecord> modelCalls,
        CancellationToken ct)
    {
        List<OutboundMessage> replies = reply is null ? [] : [Reply(conversation, reply)];
        PricedDraft priced = turn.Priced();
        OrderDraft draft = turn.Draft;
        if (priced.HasNewSummary)
        {
            replies.Add(priced.SummaryMessage(conversation.Phone, await db.PaymentMethods.ListEnabledKindsAsync(ct), After(replies)));
            draft = draft with { ShownSummary = priced.Summary() };
        }

        return new CustomerTurn(replies, draft.ToJson(), toolCalls, modelCalls);
    }

    private static bool IsFalse(string reply, bool orderChanged, CustomerTurnState turn) =>
        reply.Length == 0
        || PricedDraft.IsSummary(reply)
        || CustomerTools.Declarations.Any(function => reply.Contains(function.Name, StringComparison.Ordinal))
        || ClaimCheck.IsFalse(reply, orderChanged, [.. turn.Menu.Prices(), .. turn.Priced().Amounts(), .. ClaimCheck.Amounts(turn.CustomerSaid)]);

    // Earlier messages with the functions that worked between them: without the calls, the model learns from its own
    // replies to say that it changed the order instead of changing it (the POC's lesson).
    private async Task<History> HistoryAsync(Message current, CancellationToken ct)
    {
        List<PastMessage> previous = await db.Messages
            .Where(m => m.ConversationId == current.ConversationId && m.Id != current.Id
                && (m.Direction == MessageDirection.Out || m.Status != MessageStatus.Pending))
            .OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id)
            .Take(options.Value.HistoryMessages)
            .Select(m => new PastMessage(m.CreatedAt, m.Direction, m.Kind == MessageKind.Image ? ImageSent : m.Body ?? ""))
            .ToListAsync(ct);
        previous.Reverse();
        if (previous.Count == 0)
        {
            return new History([], "", null);
        }

        List<PastCall> calls = await db.ToolCalls
            .Where(c => c.ConversationId == current.ConversationId && !c.IsError && c.CreatedAt >= previous[0].CreatedAt)
            .Select(c => new PastCall(c.Id, c.CreatedAt, c.ToolName, c.Arguments, c.Result))
            .ToListAsync(ct);
        ChatMessage[] messages =
        [
            .. previous.Select(m => (m.CreatedAt, Messages: new[] { m.ToChatMessage() }))
                .Concat(calls.Select(c => (c.CreatedAt, Messages: c.ToChatMessages())))
                .OrderBy(entry => entry.CreatedAt)
                .SelectMany(entry => entry.Messages),
        ];
        return new History(
            messages,
            string.Join(' ', previous.Where(m => m.Direction == MessageDirection.In).Select(m => m.Body)),
            previous.LastOrDefault(m => m.Direction == MessageDirection.Out)?.Body);
    }

    private OutboundMessage Reply(Conversation conversation, string text) => OutboundMessage.TextOnly(conversation.Phone, text, clock.GetUtcNow());

    // A second reply of the same turn goes a millisecond later, so the chat keeps their order.
    private DateTimeOffset After(List<OutboundMessage> replies) =>
        replies.Count == 0 ? clock.GetUtcNow() : replies[^1].CreatedAt.AddMilliseconds(1);

    [LoggerMessage(Level = LogLevel.Information, Message = "The model's reply to message {MessageId} was false or left out what the customer asked; it is asked to correct it")]
    private static partial void LogCorrected(ILogger logger, Guid messageId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The model gave no valid reply to message {MessageId}; the customer is asked to say it again")]
    private static partial void LogNotUnderstood(ILogger logger, Guid messageId);

    private sealed record History(IReadOnlyList<ChatMessage> Messages, string CustomerSaid, string? LastReply);

    private sealed record PastMessage(DateTimeOffset CreatedAt, MessageDirection Direction, string Body)
    {
        public ChatMessage ToChatMessage() => Direction == MessageDirection.In
            ? new ChatMessage(ChatRole.User, Body)
            : new ChatMessage(ChatRole.Assistant, PricedDraft.IsSummary(Body) ? SummaryShown : Body);
    }

    private sealed record PastCall(Guid Id, DateTimeOffset CreatedAt, string ToolName, string Arguments, string Result)
    {
        public ChatMessage[] ToChatMessages()
        {
            string id = Id.ToString();
            return
            [
                new(ChatRole.Assistant, [new FunctionCallContent(id, ToolName, JsonSerializer.Deserialize<Dictionary<string, object?>>(Arguments))]),
                new(ChatRole.Tool, [new FunctionResultContent(id, JsonSerializer.Deserialize<string>(Result))]),
            ];
        }
    }
}
