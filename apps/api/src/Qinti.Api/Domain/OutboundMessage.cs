using System.Text.Json.Serialization;

namespace Qinti.Api.Domain;

/// <summary>A message Qinti sends to a number: the simulator draws it and the WhatsApp channel translates it.</summary>
/// <param name="Id">Message id; in the simulator, also the id of its SSE event.</param>
/// <param name="To">Number that receives it, in E.164.</param>
/// <param name="Text">What the person reads, with WhatsApp's format (*bold*).</param>
/// <param name="Buttons">Reply buttons, up to 3.</param>
/// <param name="List">A list to choose from; never with buttons.</param>
/// <param name="CreatedAt">When Qinti sent it, in UTC.</param>
/// <param name="OrderId">The order it is about, if only one: the comanda, the courier's order or a notice.</param>
public sealed record OutboundMessage(
    Guid Id,
    string To,
    string Text,
    IReadOnlyList<OutboundButton>? Buttons,
    [property: JsonPropertyOrder(OutboundMessage.AfterTheText)] OutboundList? List,
    [property: JsonPropertyOrder(OutboundMessage.Last)] DateTimeOffset CreatedAt,
    [property: JsonPropertyOrder(OutboundMessage.AfterTheText)] Guid? OrderId = null)
{
    // Text and Buttons are declared again below, so without an order they would be written after the others.
    private const int AfterTheText = 1;
    private const int Last = 2;

    // WhatsApp Cloud API limits: a message beyond them is rejected only when it is sent.
    public const int MaxTextLength = 4096;
    public const int MaxInteractiveTextLength = 1024;
    public const int MaxButtons = 3;

    public static OutboundMessage TextOnly(string to, string text, DateTimeOffset createdAt, Guid? orderId = null) =>
        new(Guid.CreateVersion7(), to, text, Buttons: null, List: null, createdAt, orderId);

    /// <summary>What the person reads, with WhatsApp's format (*bold*).</summary>
    public string Text { get; } = WhatsAppLimit.Check(Text, Buttons is null && List is null ? MaxTextLength : MaxInteractiveTextLength);

    /// <summary>Reply buttons, up to 3.</summary>
    public IReadOnlyList<OutboundButton>? Buttons { get; } = Buttons switch
    {
        not null when List is not null => throw new ArgumentException("A WhatsApp message has buttons or a list, not both.", nameof(Buttons)),
        { Count: 0 or > MaxButtons } => throw new ArgumentException($"WhatsApp allows 1 to {MaxButtons} buttons.", nameof(Buttons)),
        _ => Buttons,
    };
}

/// <summary>A reply button. Tapping it sends its id back.</summary>
public sealed record OutboundButton(string Id, string Title)
{
    public const int MaxTitleLength = 20;

    public string Id { get; } = WhatsAppLimit.Check(Id, int.MaxValue);

    public string Title { get; } = WhatsAppLimit.Check(Title, MaxTitleLength);
}

/// <summary>A list: the button that opens it and its rows, up to 10.</summary>
public sealed record OutboundList(string Button, IReadOnlyList<ListRow> Rows)
{
    public const int MaxButtonLength = 20;
    public const int MaxRows = 10;

    public string Button { get; } = WhatsAppLimit.Check(Button, MaxButtonLength);

    public IReadOnlyList<ListRow> Rows { get; } = Rows is { Count: > 0 and <= MaxRows }
        ? Rows
        : throw new ArgumentException($"A WhatsApp list has 1 to {MaxRows} rows.", nameof(Rows));
}

/// <summary>A row of a list. Choosing it sends its id back.</summary>
public sealed record ListRow(string Id, string Title, string? Description)
{
    public const int MaxTitleLength = 24;
    public const int MaxDescriptionLength = 72;

    public string Id { get; } = WhatsAppLimit.Check(Id, int.MaxValue);

    public string Title { get; } = WhatsAppLimit.Check(Title, MaxTitleLength);

    public string? Description { get; } = Description is null ? null : WhatsAppLimit.Check(Description, MaxDescriptionLength);
}

internal static class WhatsAppLimit
{
    public static string Check(string value, int maxLength, [System.Runtime.CompilerServices.CallerArgumentExpression(nameof(value))] string? name = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, name);
        return value.Length <= maxLength ? value : throw new ArgumentException($"WhatsApp allows at most {maxLength} characters.", name);
    }
}
