using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Api.Infrastructure.Channels;

// Translates each OutboundMessage to WhatsApp Cloud API: POST /{phone-number-id}/messages with the token the channel
// names. Neither the number nor the text reaches the logs (docs/security.md 6).
internal sealed partial class WhatsAppChannel(IHttpClientFactory http, IOptions<WhatsAppOptions> options, ILogger<WhatsAppChannel> logger)
    : IMessageChannel
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public ChannelKind Kind => ChannelKind.Whatsapp;

    public async Task<bool> SendAsync(Channel channel, OutboundMessage message, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(channel);
        ArgumentNullException.ThrowIfNull(message);
        string? token = options.Value.AccessTokenFor(channel.AccessTokenRef);
        if (token is null)
        {
            LogMissingToken(logger, message.Id, channel.Id);
            return false;
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri($"{Uri.EscapeDataString(channel.ExternalId)}/messages", UriKind.Relative))
        {
            Content = JsonContent.Create(PayloadOf(message), options: Json),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        try
        {
            using HttpResponseMessage response = await http.CreateClient(ChannelsConfiguration.WhatsAppHttpClient).SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                MetaError? error = await ReadErrorAsync(response, ct);
                LogRejected(logger, message.Id, (int)response.StatusCode, error?.Code, error?.Message);
            }

            return response.IsSuccessStatusCode;
        }
        catch (Exception ex) when (ex is HttpRequestException || (ex is TaskCanceledException && !ct.IsCancellationRequested))
        {
            LogUnreachable(logger, ex, message.Id);
            return false;
        }
    }

    // WhatsApp wants the number without the plus sign; a message with buttons or a list is "interactive".
    private static object PayloadOf(OutboundMessage message) => new
    {
        MessagingProduct = "whatsapp",
        RecipientType = "individual",
        To = message.To.TrimStart('+'),
        Type = IsPlainText(message) ? "text" : "interactive",
        Text = IsPlainText(message) ? new { Body = message.Text, PreviewUrl = false } : null,
        Interactive = InteractiveOf(message),
    };

    private static bool IsPlainText(OutboundMessage message) => message.Buttons is null && message.List is null;

    private static object? InteractiveOf(OutboundMessage message) => (message.Buttons, message.List) switch
    {
        ({ } buttons, _) => new
        {
            Type = "button",
            Body = new { message.Text },
            Action = new { Buttons = buttons.Select(button => new { Type = "reply", Reply = new { button.Id, button.Title } }) },
        },
        (_, { } list) => new
        {
            Type = "list",
            Body = new { message.Text },
            Action = new { list.Button, Sections = new[] { new { Rows = list.Rows.Select(row => new { row.Id, row.Title, row.Description }) } } },
        },
        _ => null,
    };

    private static async Task<MetaError?> ReadErrorAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            await using Stream body = await response.Content.ReadAsStreamAsync(ct);
            return (await JsonSerializer.DeserializeAsync<MetaErrorResponse>(body, Json, ct))?.Error;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Message {MessageId} was not sent: channel {ChannelId} has no WhatsApp token in the secrets")]
    private static partial void LogMissingToken(ILogger logger, Guid messageId, Guid channelId);

    [LoggerMessage(Level = LogLevel.Error, Message = "WhatsApp rejected message {MessageId} with HTTP {Status}: Meta error {MetaCode}, {MetaMessage}")]
    private static partial void LogRejected(ILogger logger, Guid messageId, int status, int? metaCode, string? metaMessage);

    [LoggerMessage(Level = LogLevel.Error, Message = "Message {MessageId} was not sent: WhatsApp did not answer")]
    private static partial void LogUnreachable(ILogger logger, Exception exception, Guid messageId);

    private sealed record MetaErrorResponse(MetaError? Error);

    private sealed record MetaError(int? Code, string? Message);
}
