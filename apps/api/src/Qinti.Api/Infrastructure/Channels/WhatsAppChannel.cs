using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Api.Infrastructure.Channels;

// Translates each OutboundMessage to WhatsApp Cloud API: POST /{phone-number-id}/messages with the token the channel
// names. Neither the number nor the text reaches the logs (docs/security.md 6).
internal sealed partial class WhatsAppChannel(
    IHttpClientFactory http, IOptions<WhatsAppOptions> options, TimeProvider clock, ILogger<WhatsAppChannel> logger)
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

        // Both of the founder's WhatsApp tests lost the summary to a dropped connection (2026-12-26), so a send that fails
        // on the way is tried again. If Meta got it and only its answer was lost, the customer reads it twice: better than
        // never. Meanwhile only this conversation waits (MessageWorker).
        TimeSpan wait = options.Value.FirstRetryDelay;
        for (int attempt = 1; ; attempt++)
        {
            Attempt result = await TrySendAsync(channel.ExternalId, token, message, attempt, ct);
            if (result != Attempt.FailedOnTheWay)
            {
                return result == Attempt.Sent;
            }

            if (attempt > options.Value.SendRetries)
            {
                LogGaveUp(logger, message.Id, attempt);
                return false;
            }

            LogRetrying(logger, message.Id, wait.TotalSeconds);
            await Task.Delay(wait, clock, ct);
            wait *= 2;
        }
    }

    // Each attempt builds its own request: an HttpRequestMessage is sent only once.
    private async Task<Attempt> TrySendAsync(string phoneNumberId, string token, OutboundMessage message, int attempt, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri($"{Uri.EscapeDataString(phoneNumberId)}/messages", UriKind.Relative))
        {
            Content = JsonContent.Create(PayloadOf(message), options: Json),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        try
        {
            using HttpResponseMessage response = await http.CreateClient(ChannelsConfiguration.WhatsAppHttpClient).SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
            {
                return Attempt.Sent;
            }

            MetaError? error = await ReadErrorAsync(response, ct);
            if (IsMetasTrouble(response.StatusCode))
            {
                LogMetaFailed(logger, message.Id, attempt, (int)response.StatusCode, error?.Code, error?.Message);
                return Attempt.FailedOnTheWay;
            }

            LogRejected(logger, message.Id, (int)response.StatusCode, error?.Code, error?.Message);
            return Attempt.Refused;
        }
        catch (Exception ex) when (ex is HttpRequestException || (ex is TaskCanceledException && !ct.IsCancellationRequested))
        {
            LogUnreachable(logger, ex, message.Id, attempt);
            return Attempt.FailedOnTheWay;
        }
    }

    // A 5xx or a 429 is Meta's own trouble and may pass; any other 4xx says the message itself is wrong.
    private static bool IsMetasTrouble(HttpStatusCode status) => status == HttpStatusCode.TooManyRequests || (int)status >= 500;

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

    [LoggerMessage(Level = LogLevel.Warning, Message = "Message {MessageId} did not reach WhatsApp on attempt {Attempt}")]
    private static partial void LogUnreachable(ILogger logger, Exception exception, Guid messageId, int attempt);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Message {MessageId} failed on attempt {Attempt} with HTTP {Status}: Meta error {MetaCode}, {MetaMessage}")]
    private static partial void LogMetaFailed(ILogger logger, Guid messageId, int attempt, int status, int? metaCode, string? metaMessage);

    [LoggerMessage(Level = LogLevel.Information, Message = "Message {MessageId} goes to WhatsApp again in {Seconds} s")]
    private static partial void LogRetrying(ILogger logger, Guid messageId, double seconds);

    [LoggerMessage(Level = LogLevel.Error, Message = "Message {MessageId} was not sent: WhatsApp did not take it in {Attempts} attempts")]
    private static partial void LogGaveUp(ILogger logger, Guid messageId, int attempts);

    private enum Attempt { Sent, FailedOnTheWay, Refused }

    private sealed record MetaErrorResponse(MetaError? Error);

    private sealed record MetaError(int? Code, string? Message);
}
