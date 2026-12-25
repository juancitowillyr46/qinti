namespace Qinti.Api.Features.Simulator.ListChannels;

/// <summary>A test channel: its business, the number customers write to and the members.</summary>
/// <param name="ChannelId">Test channel (SIMULATOR), for the other routes of the simulator.</param>
/// <param name="BusinessName">Name of the business.</param>
/// <param name="DisplayPhone">Number of the business, as its customers see it.</param>
/// <param name="Members">Numbers with a role; any other number writes as a customer.</param>
public sealed record SimulatorChannelResponse(Guid ChannelId, string BusinessName, string DisplayPhone, IReadOnlyList<SimulatorMemberResponse> Members);
