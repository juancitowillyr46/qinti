namespace Qinti.Api.Features.Simulator.ListChannels;

/// <summary>The test businesses, to set up the phones of the simulator.</summary>
/// <param name="Items">One per active test channel.</param>
public sealed record ListChannelsResponse(IReadOnlyList<SimulatorChannelResponse> Items);
