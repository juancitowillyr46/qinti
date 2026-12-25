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
/// <param name="Status">IN: PENDING, PROCESSED, FAILED or IGNORED. OUT: SENT, DELIVERED, READ or FAILED.</param>
/// <param name="CreatedAt">When it was received or sent, in UTC.</param>
public sealed record MessageResponse(
    Guid Id,
    MessageDirection Direction,
    MessageKind Kind,
    string? Text,
    IReadOnlyList<OutboundButton>? Buttons,
    OutboundList? List,
    MessageStatus Status,
    DateTimeOffset CreatedAt)
{
    internal static MessageResponse From(Message message)
    {
        MessagePayload payload = message.ReadPayload();
        return new MessageResponse(
            message.Id, message.Direction, message.Kind, message.Body, payload.Buttons, payload.List, message.Status, message.CreatedAt);
    }
}
