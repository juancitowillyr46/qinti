using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Api.Features.Simulator.ListMessages;

/// <summary>A message of the chat: written by the number (IN) or sent by Qinti (OUT).</summary>
/// <param name="Id">Message id; in OUT, the same as the id of its SSE event.</param>
/// <param name="Direction">IN or OUT.</param>
/// <param name="Kind">TEXT, BUTTON_REPLY, LIST_REPLY, IMAGE, DOCUMENT, INTERACTIVE or UNSUPPORTED.</param>
/// <param name="Text">Visible text.</param>
/// <param name="Buttons">Buttons Qinti sent with the text, up to 3.</param>
/// <param name="List">List Qinti sent with the text; never with buttons.</param>
/// <param name="OrderId">OUT: the order it is about, if only one, such as the comanda of the cashier.</param>
/// <param name="Status">IN: PENDING, PROCESSED, FAILED or IGNORED. OUT: SENT, DELIVERED, READ or FAILED.</param>
/// <param name="CreatedAt">When it was received or sent, in UTC.</param>
public sealed record MessageResponse(
    Guid Id,
    MessageDirection Direction,
    MessageKind Kind,
    string? Text,
    IReadOnlyList<OutboundButton>? Buttons,
    OutboundList? List,
    Guid? OrderId,
    MessageStatus Status,
    DateTimeOffset CreatedAt)
{
    internal static MessageResponse From(
        Guid id, MessageDirection direction, MessageKind kind, string? body, string? payload, Guid? orderId, MessageStatus status, DateTimeOffset createdAt)
    {
        var read = MessagePayload.Read(payload);
        return new MessageResponse(id, direction, kind, body, read.Buttons, read.List, orderId, status, createdAt);
    }
}
