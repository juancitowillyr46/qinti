using Microsoft.AspNetCore.Mvc;

namespace Qinti.Api.Features.Simulator;

/// <summary>A phone of the simulator: a number on a test channel.</summary>
/// <param name="ChannelId">Test channel (SIMULATOR).</param>
/// <param name="Phone">Number, as people type it; it is normalized to E.164.</param>
public sealed record ChatQuery([FromQuery(Name = "channelId")] Guid? ChannelId, [FromQuery(Name = "phone")] string? Phone);
