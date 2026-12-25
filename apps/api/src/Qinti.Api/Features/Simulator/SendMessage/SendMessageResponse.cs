using Qinti.Api.Infrastructure.Database;

namespace Qinti.Api.Features.Simulator.SendMessage;

/// <summary>The message was saved and is answered in the background.</summary>
/// <param name="MessageId">Id of the saved message; the same one when the external id repeats.</param>
/// <param name="Status">PENDING until it is answered.</param>
public sealed record SendMessageResponse(Guid MessageId, MessageStatus Status);
