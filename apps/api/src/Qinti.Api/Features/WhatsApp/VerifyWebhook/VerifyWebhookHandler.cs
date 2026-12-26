using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Channels;

namespace Qinti.Api.Features.WhatsApp.VerifyWebhook;

// Step 0 of docs/security.md 3.
internal sealed class VerifyWebhookHandler(IOptions<WhatsAppOptions> options)
{
    private const string Subscribe = "subscribe";

    public Result<string> Handle(VerifyWebhookQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        return query.Mode == Subscribe && IsTheVerifyToken(query.VerifyToken) && !string.IsNullOrEmpty(query.Challenge)
            ? query.Challenge
            : WhatsAppErrors.InvalidVerifyToken;
    }

    private bool IsTheVerifyToken(string? token) =>
        options.Value.VerifyToken is { Length: > 0 } verifyToken
        && token is not null
        && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(token), Encoding.UTF8.GetBytes(verifyToken));
}
