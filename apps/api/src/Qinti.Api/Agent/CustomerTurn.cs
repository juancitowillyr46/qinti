using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Api.Agent;

// What answering a customer's message decided, before anything is saved. The agent works outside any transaction,
// because a call to the model can take a minute on a CPU; MessageProcessor saves it all at once afterwards, and runs
// there the step of the order, if any.
internal sealed record CustomerTurn(
    IReadOnlyList<OutboundMessage> Replies,
    string? Draft,
    IReadOnlyList<ToolCallRecord> ToolCalls,
    IReadOnlyList<ModelCallRecord> ModelCalls,
    OrderStep? Step = null)
{
    public static readonly CustomerTurn Silent = new([], Draft: null, [], []);

    public static CustomerTurn Say(OutboundMessage reply, string? draft = null) => new([reply], draft, [], []);

    public static CustomerTurn Do(OrderStep step) => new([], Draft: null, [], [], step);

    public CustomerTurn Then(CustomerTurn stepDone) =>
        this with { Replies = [.. Replies, .. stepDone.Replies], Draft = stepDone.Draft ?? Draft, Step = null };
}

internal sealed record ToolCallRecord(string ToolName, string Arguments, string Result, bool IsError, TimeSpan Duration, DateTimeOffset At)
{
    public ToolCall ToEntity(Guid conversationId, Guid messageId) => new()
    {
        ConversationId = conversationId,
        MessageId = messageId,
        ToolName = ToolName,
        Arguments = Arguments,
        Result = Result,
        IsError = IsError,
        DurationMs = (int)Duration.TotalMilliseconds,
        CreatedAt = At,
    };
}

internal sealed record ModelCallRecord(string Model, long? InputTokens, long? OutputTokens, TimeSpan Duration, DateTimeOffset At)
{
    public ModelCall ToEntity(Guid conversationId, Guid messageId) => new()
    {
        ConversationId = conversationId,
        MessageId = messageId,
        Model = Model,
        InputTokens = (int?)InputTokens,
        OutputTokens = (int?)OutputTokens,
        DurationMs = (int)Duration.TotalMilliseconds,
        CreatedAt = At,
    };
}
