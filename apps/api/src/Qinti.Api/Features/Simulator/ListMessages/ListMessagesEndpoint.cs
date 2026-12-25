using Qinti.Api.Infrastructure.Http;

namespace Qinti.Api.Features.Simulator.ListMessages;

internal static class ListMessagesEndpoint
{
    public static void Map(IEndpointRouteBuilder simulator) =>
        simulator.MapGet("/messages", async ([AsParameters] ChatQuery query, ListMessagesHandler handler, CancellationToken ct) =>
                (await handler.Handle(query, ct)).ToOk())
            .WithValidation<ChatQuery>()
            .WithName("ListMessages")
            .WithSummary("The chat of a number with a test business, to draw it again after reloading")
            .Produces<ListMessagesResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);
}
