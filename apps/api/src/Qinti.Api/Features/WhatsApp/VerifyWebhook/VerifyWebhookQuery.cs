using Microsoft.AspNetCore.Mvc;

namespace Qinti.Api.Features.WhatsApp.VerifyWebhook;

/// <summary>What Meta sends when the webhook's address is saved in the app.</summary>
/// <param name="Mode">Always "subscribe".</param>
/// <param name="VerifyToken">The verify token typed in the app; it must match the API's.</param>
/// <param name="Challenge">What the API answers if the token matches.</param>
public sealed record VerifyWebhookQuery(
    [FromQuery(Name = "hub.mode")] string? Mode,
    [FromQuery(Name = "hub.verify_token")] string? VerifyToken,
    [FromQuery(Name = "hub.challenge")] string? Challenge);
