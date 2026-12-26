using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Integration.Tests;

// Meta's side of the webhook in the tests: the bodies it sends for the field "messages" of WhatsApp Cloud API, signed
// with the app's secret like Meta signs them, and the business's chat on its WhatsApp channel, read from the database
// because the simulator's endpoints only show test channels.
internal static class MetaWebhook
{
    private static readonly Uri Webhook = new("/api/v1/webhooks/whatsapp", UriKind.Relative);
    private static readonly TimeSpan MaxWait = TimeSpan.FromSeconds(5);

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static string Text(TestBusiness business, string from, string text) =>
        Text(business.WhatsAppPhoneNumberId, business.WabaId, from, text);

    public static string Text(string phoneNumberId, string wabaId, string from, string text) =>
        Notification(phoneNumberId, wabaId, Message(from, "text", text: new { Body = text }));

    public static string ButtonReply(TestBusiness business, string from, string buttonId, string title) =>
        Notification(
            business.WhatsAppPhoneNumberId,
            business.WabaId,
            Message(from, "interactive", interactive: new { Type = "button_reply", ButtonReply = new { Id = buttonId, Title = title } }));

    public static async Task<HttpResponseMessage> PostToWebhookAsync(this HttpClient api, string body, string secret = ApiFactory.WhatsAppAppSecret)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(body);
        using var request = new HttpRequestMessage(HttpMethod.Post, Webhook) { Content = new ByteArrayContent(bytes) };
        request.Content.Headers.ContentType = new("application/json");
        request.Headers.Add("X-Hub-Signature-256", "sha256=" + Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), bytes)));
        return await api.SendAsync(request);
    }

    // Waits until every message of the number is answered and returns its chat as "IN text" and "OUT text".
    public static async Task<string[]> WhatsAppChatWhenAnsweredAsync(this DatabaseFixture db, TestBusiness business, string phone)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(business);
        DateTime deadline = DateTime.UtcNow + MaxWait;
        while (true)
        {
            await using AppDbContext context = db.CreatePostgresContext(business.TenantId);
            var chat = await context.Messages
                .Where(m => context.Conversations.Any(c => c.Id == m.ConversationId && c.ChannelId == business.WhatsAppChannelId && c.Phone == phone))
                .OrderBy(m => m.CreatedAt).ThenBy(m => m.Id)
                .Select(m => new { m.Direction, m.Body, m.Status })
                .ToListAsync();
            bool answered = chat.All(m => m.Status != MessageStatus.Pending);
            if (answered || DateTime.UtcNow > deadline)
            {
                Assert.True(answered, $"The messages were not answered within {MaxWait.TotalSeconds} seconds.");
                return [.. chat.Select(m => $"{(m.Direction == MessageDirection.In ? "IN" : "OUT")} {m.Body}")];
            }

            await Task.Delay(TimeSpan.FromMilliseconds(50));
        }
    }

    // Waits until the business's last message to the number has this status: a reply turns FAILED only after its send.
    public static async Task WhatsAppReplyReachesAsync(this DatabaseFixture db, TestBusiness business, string phone, MessageStatus status)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(business);
        DateTime deadline = DateTime.UtcNow + MaxWait;
        while (true)
        {
            await using AppDbContext context = db.CreatePostgresContext(business.TenantId);
            MessageStatus? last = await context.Messages
                .Where(m => m.Direction == MessageDirection.Out
                    && context.Conversations.Any(c => c.Id == m.ConversationId && c.ChannelId == business.WhatsAppChannelId && c.Phone == phone))
                .OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id)
                .Select(m => (MessageStatus?)m.Status)
                .FirstOrDefaultAsync();
            if (last == status || DateTime.UtcNow > deadline)
            {
                Assert.Equal(status, last);
                return;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(50));
        }
    }

    private static object Message(string from, string type, object? text = null, object? interactive = null) => new
    {
        From = from.TrimStart('+'),
        Id = $"wamid.{Guid.NewGuid():N}",
        Timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture),
        Type = type,
        Text = text,
        Interactive = interactive,
    };

    private static string Notification(string phoneNumberId, string wabaId, object message) => JsonSerializer.Serialize(
        new
        {
            Object = "whatsapp_business_account",
            Entry = new[]
            {
                new
                {
                    Id = wabaId,
                    Changes = new[]
                    {
                        new
                        {
                            Field = "messages",
                            Value = new
                            {
                                MessagingProduct = "whatsapp",
                                Metadata = new { DisplayPhoneNumber = "573000000002", PhoneNumberId = phoneNumberId },
                                Messages = new[] { message },
                            },
                        },
                    },
                },
            },
        },
        Json);
}
