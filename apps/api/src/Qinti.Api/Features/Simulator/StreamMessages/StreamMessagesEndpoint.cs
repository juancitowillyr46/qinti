using System.Net.ServerSentEvents;
using Microsoft.AspNetCore.Mvc;
using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Http;

namespace Qinti.Api.Features.Simulator.StreamMessages;

internal static class StreamMessagesEndpoint
{
    private const string LastEventIdHeader = "Last-Event-ID";
    private const string EventStream = "text/event-stream";

    public static void Map(IEndpointRouteBuilder simulator) =>
        simulator.MapGet("/stream", async (
                [AsParameters] ChatQuery query,
                [FromHeader(Name = LastEventIdHeader)] string? lastEventId,
                StreamMessagesHandler handler,
                CancellationToken ct) =>
            {
                Result<IAsyncEnumerable<SseItem<OutboundMessage>>> stream = await handler.Handle(query, lastEventId, ct);
                return stream.IsSuccess ? TypedResults.ServerSentEvents(stream.Value) : stream.Error.ToProblem();
            })
            .WithValidation<ChatQuery>()
            .WithName("StreamMessages")
            .WithSummary("What Qinti sends to a number, live, as server-sent events; with Last-Event-ID it first sends what was missed")
            .Produces<OutboundMessage>(StatusCodes.Status200OK, EventStream)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);
}
