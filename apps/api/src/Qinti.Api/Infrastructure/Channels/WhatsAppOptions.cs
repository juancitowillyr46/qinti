using System.ComponentModel.DataAnnotations;

namespace Qinti.Api.Infrastructure.Channels;

// The secrets live in User Secrets or in environment variables, never here (docs/security.md 6). Without them the API
// still starts, as in CI: the webhook then rejects every request and nothing goes out through WhatsApp.
public sealed class WhatsAppOptions
{
    public const string Section = "WhatsApp";

    // Meta signs each webhook request with the app's secret.
    public string? AppSecret { get; set; }

    // The Meta app sends it once, when the webhook's address is saved.
    public string? VerifyToken { get; set; }

    // A channel keeps only the name of its token (channels.access_token_ref); the token itself is kept here under that name.
    public Dictionary<string, string> AccessTokens { get; } = new(StringComparer.OrdinalIgnoreCase);

    [Required]
    public Uri GraphApi { get; set; } = new("https://graph.facebook.com/v26.0/");

    public string? AccessTokenFor(string? reference) =>
        reference is not null && AccessTokens.TryGetValue(reference, out string? token) && !string.IsNullOrWhiteSpace(token) ? token : null;
}
