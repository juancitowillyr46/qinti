using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Http;

namespace Qinti.Api.Features.WhatsApp.VerifyWebhook;

internal static class VerifyWebhookEndpoint
{
    public static void Map(IEndpointRouteBuilder webhook) =>
        webhook.MapGet("", ([AsParameters] VerifyWebhookQuery query, VerifyWebhookHandler handler) =>
            {
                Result<string> challenge = handler.Handle(query);
                return challenge.IsSuccess ? Results.Text(challenge.Value) : challenge.Error.ToProblem();
            })
            .WithName("VerifyWebhook")
            .WithSummary("Meta's check when the webhook's address is saved: it answers hub.challenge if hub.verify_token matches")
            .Produces<string>(StatusCodes.Status200OK, "text/plain")
            .ProducesProblem(StatusCodes.Status403Forbidden);
}
