using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Qinti.Api.Agent;
using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Channels;
using Qinti.Api.Infrastructure.Database;
using Qinti.Api.Infrastructure.Tenancy;

namespace Qinti.Api.Features.WhatsApp.ReceiveMessages;

// Steps 2 to 6 of docs/security.md 3: only what Meta signed is read, and the business of each message comes only from
// the channel that received it, found by its phone number id and its WABA. A notification can carry messages to
// several businesses; one for an unknown channel is answered 200 too, so Meta does not send it again.
internal sealed partial class ReceiveMessagesHandler(
    AppDbContext db,
    Inbox inbox,
    WhatsAppMedia media,
    IServiceScopeFactory scopes,
    IOptions<WhatsAppOptions> options,
    ILogger<ReceiveMessagesHandler> logger)
{
    private const string MessagesField = "messages";

    public async Task<Result<int>> Handle(byte[] body, string? signature, CancellationToken ct)
    {
        if (!WhatsAppSignature.IsValid(body, signature, options.Value.AppSecret))
        {
            return WhatsAppErrors.InvalidSignature;
        }

        if (Read(body) is not { } notification)
        {
            return WhatsAppErrors.InvalidNotification;
        }

        int received = 0;
        foreach ((string? wabaId, WebhookValue value) in MessagesOf(notification))
        {
            if (await ResolveAsync(value.Metadata?.PhoneNumberId, wabaId, ct) is not { } channel)
            {
                continue;
            }

            foreach (WebhookMessage message in value.Messages!)
            {
                if (await ToInboundAsync(channel, message, ct) is not { } inbound)
                {
                    LogWithoutSender(logger, message.Id);
                    continue;
                }

                await inbox.ReceiveAsync(channel, inbound, ct);
                received++;
            }
        }

        return received;
    }

    private static ReceiveMessagesRequest? Read(byte[] body)
    {
        try
        {
            return JsonSerializer.Deserialize<ReceiveMessagesRequest>(body, JsonSerializerOptions.Web);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static IEnumerable<(string? WabaId, WebhookValue Value)> MessagesOf(ReceiveMessagesRequest notification) =>
        from entry in notification.Entry ?? []
        from change in entry.Changes ?? []
        where change.Field == MessagesField && change.Value?.Messages is { Count: > 0 }
        select (entry.Id, change.Value);

    private async Task<ResolvedChannel?> ResolveAsync(string? phoneNumberId, string? wabaId, CancellationToken ct)
    {
        ResolvedChannel? channel = phoneNumberId is null || wabaId is null
            ? null
            : await db.ResolveActiveChannelAsync(ChannelKind.Whatsapp, phoneNumberId, wabaId, ct);
        if (channel is null)
        {
            LogUnknownChannel(logger, phoneNumberId, wabaId);
        }

        return channel;
    }

    private async Task<InboundMessage?> ToInboundAsync(ResolvedChannel channel, WebhookMessage message, CancellationToken ct)
    {
        if (PhoneNumber.Normalize("+" + message.From) is not { } from || message.Id is not { Length: > 0 } externalId)
        {
            return null;
        }

        byte[]? image = message is { Type: "image", Image.Id: { } mediaId } ? await DownloadImageAsync(channel, mediaId, ct) : null;
        InboundMessage Inbound(MessageKind kind, string? text = null, string? buttonId = null) => new(from, externalId, kind, text, buttonId, image);
        return message switch
        {
            { Type: "text", Text.Body: { Length: > 0 } text } => Inbound(MessageKind.Text, Limited(text)),
            { Type: "interactive", Interactive.ButtonReply: { Id: { } id } button } => Inbound(MessageKind.ButtonReply, button.Title, id),
            { Type: "interactive", Interactive.ListReply: { Id: { } id } row } => Inbound(MessageKind.ListReply, row.Title, id),
            { Type: "image" } when image is not null => Inbound(MessageKind.Image, message.Image!.Caption),
            { Type: "document" } => Inbound(MessageKind.Document, message.Document?.Caption),
            _ => Inbound(MessageKind.Unsupported),
        };
    }

    // The token's name is the channel's, so it is read in the scope of its business.
    private async Task<byte[]?> DownloadImageAsync(ResolvedChannel channel, string mediaId, CancellationToken ct)
    {
        string? accessTokenRef;
        await using (AsyncServiceScope scope = scopes.OpenTenantScope(channel.TenantId))
        {
            accessTokenRef = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Channels
                .Where(c => c.Id == channel.ChannelId)
                .Select(c => c.AccessTokenRef)
                .SingleAsync(ct);
        }

        return await media.DownloadImageAsync(accessTokenRef, mediaId, ct);
    }

    // A person can write up to 65,536 characters, and each answer costs a call to the model: the text is cut at the
    // limit of a message the business sends, without splitting an emoji (docs/security.md 6).
    private static string Limited(string text)
    {
        if (text.Length <= OutboundMessage.MaxTextLength)
        {
            return text;
        }

        int length = char.IsHighSurrogate(text[OutboundMessage.MaxTextLength - 1]) ? OutboundMessage.MaxTextLength - 1 : OutboundMessage.MaxTextLength;
        return text[..length];
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "WhatsApp messages to phone number id {PhoneNumberId} of WABA {WabaId} ignored: no active channel of an active business has them")]
    private static partial void LogUnknownChannel(ILogger logger, string? phoneNumberId, string? wabaId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "WhatsApp message {ExternalId} ignored: it has no id or no sender's number")]
    private static partial void LogWithoutSender(ILogger logger, string? externalId);
}
