using Microsoft.AspNetCore.Mvc;
using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Channels;
using Qinti.Api.Infrastructure.Http;

namespace Qinti.Api.Features.WhatsApp.ReceiveMessages;

internal static class ReceiveMessagesEndpoint
{
    // Meta's limit for a notification.
    private const long MaxBodyBytes = 3 * 1024 * 1024;

    public static void Map(IEndpointRouteBuilder webhook) =>
        webhook.MapPost("", async (
                HttpRequest request,
                [FromHeader(Name = WhatsAppSignature.Header)] string? signature,
                ReceiveMessagesHandler handler,
                CancellationToken ct) =>
            {
                Result<int> received = await handler.Handle(await ReadBodyAsync(request, ct), signature, ct);
                return received.IsSuccess ? Results.Ok() : received.Error.ToProblem();
            })
            .WithMetadata(new RequestSizeLimitAttribute(MaxBodyBytes))
            .Accepts<ReceiveMessagesRequest>("application/json")
            .WithName("ReceiveMessages")
            .WithSummary("Meta's notification with the messages people send: signed with the app's secret, saved and answered in the background")
            .Produces(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge);

    // The signature is over the raw body, so it is read as bytes before any JSON.
    private static async Task<byte[]> ReadBodyAsync(HttpRequest request, CancellationToken ct)
    {
        using var body = new MemoryStream();
        await request.Body.CopyToAsync(body, ct);
        return body.ToArray();
    }
}
