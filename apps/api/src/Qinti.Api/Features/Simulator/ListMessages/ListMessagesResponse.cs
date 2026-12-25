namespace Qinti.Api.Features.Simulator.ListMessages;

/// <summary>The chat of a number with a test business, oldest first.</summary>
/// <param name="Items">Its messages, in both directions.</param>
public sealed record ListMessagesResponse(IReadOnlyList<MessageResponse> Items);
