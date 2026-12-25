using Qinti.Api.Infrastructure.Http;

namespace Qinti.Api.Features.Simulator.SendMessage;

internal static class SendMessageEndpoint
{
    public static void Map(IEndpointRouteBuilder simulator) =>
        simulator.MapPost("/messages", async (SendMessageRequest request, SendMessageHandler handler, CancellationToken ct) =>
                (await handler.Handle(request, ct)).ToAccepted())
            .WithValidation<SendMessageRequest>()
            .WithName("SendMessage")
            .WithSummary("Write to a test business as any number; the message is saved and answered in the background")
            .Produces<SendMessageResponse>(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);
}
