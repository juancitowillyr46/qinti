namespace Qinti.ConsoleClient;

// What the console reads from the simulator's JSON (the contract is apps/api/openapi/v1.json).
internal sealed record ChannelList(IReadOnlyList<TestChannel> Items);

internal sealed record TestChannel(Guid ChannelId, string BusinessName, string DisplayPhone, IReadOnlyList<TestMember> Members);

internal sealed record TestMember(string Phone, string Name, IReadOnlyList<string> Roles);

internal sealed record OutboundMessage(Guid Id, string To, string Text, IReadOnlyList<OutboundButton>? Buttons, OutboundList? List, DateTimeOffset CreatedAt);

internal sealed record OutboundButton(string Id, string Title);

internal sealed record OutboundList(string Button, IReadOnlyList<ListRow> Rows);

internal sealed record ListRow(string Id, string Title, string? Description);

internal sealed record Problem(string? Detail, IReadOnlyDictionary<string, string[]>? Errors);

internal sealed record SentMessage(Guid MessageId);

internal sealed record MessageList(IReadOnlyList<ChatMessage> Items);

internal sealed record ChatMessage(Guid Id, string Direction, string? Text, IReadOnlyList<OutboundButton>? Buttons, OutboundList? List, string Status)
{
    public bool IsFromQinti => Direction == "OUT";

    public bool IsPending => Status == "PENDING";
}
