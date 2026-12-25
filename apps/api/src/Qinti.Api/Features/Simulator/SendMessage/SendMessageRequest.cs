namespace Qinti.Api.Features.Simulator.SendMessage;

/// <summary>A message the simulator or the console writes as a number.</summary>
/// <param name="ChannelId">Test channel (SIMULATOR) that receives it.</param>
/// <param name="From">Number that writes, as people type it; it is normalized to E.164.</param>
/// <param name="ExternalId">Id the simulator generates, like WhatsApp's wamid: the same id twice is saved and answered once.</param>
/// <param name="Type">TEXT, BUTTON_REPLY, LIST_REPLY or IMAGE.</param>
/// <param name="ButtonId">Id of the button or the row tapped; only with BUTTON_REPLY and LIST_REPLY.</param>
/// <param name="Text">Visible text: what the person wrote, the title of the button or the row, or the caption of the photo.</param>
/// <param name="Image">Only with IMAGE: the photo in base64, a JPEG or a PNG of up to 5 MB, like the receipt of a transfer.</param>
public sealed record SendMessageRequest(Guid? ChannelId, string? From, string? ExternalId, SimulatorMessageType? Type, string? ButtonId, string? Text, byte[]? Image);
