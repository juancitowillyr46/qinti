namespace Qinti.Api.Features.Simulator.ListChannels;

internal static class ListChannelsEndpoint
{
    public static void Map(IEndpointRouteBuilder simulator) =>
        simulator.MapGet("/channels", async (ListChannelsHandler handler, CancellationToken ct) => Results.Ok(await handler.Handle(ct)))
            .WithName("ListChannels")
            .WithSummary("The test businesses with their numbers and roles, to set up the phones of the simulator")
            .Produces<ListChannelsResponse>();
}
