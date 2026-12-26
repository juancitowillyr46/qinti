using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using Qinti.Api.Domain;

namespace Qinti.Api.Infrastructure.Channels;

// A photo a person sends through WhatsApp, like a receipt, stays with Meta: its id gives a URL that lasts 5 minutes, and
// both calls need the channel's token. Only a JPEG or a PNG of up to 5 MB is kept, read by its bytes (docs/security.md 6).
// If Meta does not answer, the exception reaches the webhook, which answers 500 so that Meta sends the notification again.
internal sealed partial class WhatsAppMedia(IHttpClientFactory http, IOptions<WhatsAppOptions> options, ILogger<WhatsAppMedia> logger)
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };

    public async Task<byte[]?> DownloadImageAsync(string? accessTokenRef, string mediaId, CancellationToken ct)
    {
        string? token = options.Value.AccessTokenFor(accessTokenRef);
        if (token is null)
        {
            LogMissingToken(logger, mediaId);
            return null;
        }

        HttpClient client = http.CreateClient(ChannelsConfiguration.WhatsAppHttpClient);
        client.MaxResponseContentBufferSize = InboundImage.MaxBytes;
        MediaUrl? media = JsonSerializer.Deserialize<MediaUrl>(await GetAsync(client, new Uri(Uri.EscapeDataString(mediaId), UriKind.Relative), token, ct), Json);
        if (media?.Url is not { Scheme: "https" } url || media.FileSize > InboundImage.MaxBytes)
        {
            LogNotAnImage(logger, mediaId);
            return null;
        }

        byte[] image = await GetAsync(client, url, token, ct);
        if (InboundImage.MimeTypeOf(image) is null)
        {
            LogNotAnImage(logger, mediaId);
            return null;
        }

        return image;
    }

    private static async Task<byte[]> GetAsync(HttpClient client, Uri uri, string token, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using HttpResponseMessage response = await client.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsByteArrayAsync(ct);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Image {MediaId} was not downloaded: its channel has no WhatsApp token in the secrets")]
    private static partial void LogMissingToken(ILogger logger, string mediaId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Image {MediaId} is not a JPEG or a PNG of up to 5 MB: it is saved as an unsupported message")]
    private static partial void LogNotAnImage(ILogger logger, string mediaId);

    private sealed record MediaUrl(Uri? Url, long? FileSize);
}
