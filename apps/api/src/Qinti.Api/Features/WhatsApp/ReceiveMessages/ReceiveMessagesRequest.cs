using System.Text.Json.Serialization;

namespace Qinti.Api.Features.WhatsApp.ReceiveMessages;

// Meta's notification for the field "messages" of WhatsApp Cloud API, with only what Qinti reads: the rest of the body,
// like the delivery statuses, is ignored. Meta writes its names in snake_case.

/// <summary>A notification of Meta's webhook for WhatsApp Cloud API.</summary>
/// <param name="Entry">One per WhatsApp Business Account (WABA).</param>
public sealed record ReceiveMessagesRequest(IReadOnlyList<WebhookEntry>? Entry);

/// <summary>The changes of a WABA.</summary>
/// <param name="Id">The WABA's id.</param>
/// <param name="Changes">What changed; Qinti reads only the field "messages".</param>
public sealed record WebhookEntry(string? Id, IReadOnlyList<WebhookChange>? Changes);

/// <summary>A change of a field of the WABA.</summary>
/// <param name="Field">"messages" for the messages people send.</param>
/// <param name="Value">The messages and the number of the business that received them.</param>
public sealed record WebhookChange(string? Field, WebhookValue? Value);

/// <summary>The messages a number of the business received.</summary>
/// <param name="Metadata">The number of the business.</param>
/// <param name="Messages">The messages; a delivery status comes without them.</param>
public sealed record WebhookValue(WebhookMetadata? Metadata, IReadOnlyList<WebhookMessage>? Messages);

/// <summary>The number of the business that received the messages.</summary>
/// <param name="PhoneNumberId">Its id in Meta, the channel's external id.</param>
public sealed record WebhookMetadata([property: JsonPropertyName("phone_number_id")] string? PhoneNumberId);

/// <summary>A message a person sent to the business.</summary>
/// <param name="From">The person's number, digits only.</param>
/// <param name="Id">The message's id in WhatsApp (wamid): a notification sent again carries the same one.</param>
/// <param name="Type">text, interactive, image, document or another type, which Qinti does not read.</param>
/// <param name="Text">The text, if the type is text.</param>
/// <param name="Interactive">The button or the row of a list the person chose, if the type is interactive.</param>
/// <param name="Image">The photo, if the type is image.</param>
/// <param name="Document">The file, if the type is document.</param>
public sealed record WebhookMessage(
    string? From,
    string? Id,
    string? Type,
    WebhookText? Text,
    WebhookInteractive? Interactive,
    WebhookMedia? Image,
    WebhookMedia? Document);

/// <summary>The text of a message.</summary>
/// <param name="Body">What the person wrote.</param>
public sealed record WebhookText(string? Body);

/// <summary>The button or the row of a list a person chose.</summary>
/// <param name="Type">button_reply or list_reply.</param>
/// <param name="ButtonReply">The button, with the id Qinti gave it.</param>
/// <param name="ListReply">The row of the list, with the id Qinti gave it.</param>
public sealed record WebhookInteractive(
    string? Type,
    [property: JsonPropertyName("button_reply")] WebhookReply? ButtonReply,
    [property: JsonPropertyName("list_reply")] WebhookReply? ListReply);

/// <summary>A button or a row of a list.</summary>
/// <param name="Id">The id Qinti gave it.</param>
/// <param name="Title">What the person read on it.</param>
public sealed record WebhookReply(string? Id, string? Title);

/// <summary>A photo or a file, kept by Meta.</summary>
/// <param name="Id">The media id, to download it from Meta with the channel's token.</param>
/// <param name="Caption">The text the person wrote with it.</param>
public sealed record WebhookMedia(string? Id, string? Caption);
