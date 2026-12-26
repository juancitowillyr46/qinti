using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Qinti.Integration.Tests;

// The simulator's endpoints as the tests use them: they read the history, never the SSE stream (docs/testing.md 4).
internal static class SimulatorApi
{
    private static readonly TimeSpan MaxWait = TimeSpan.FromSeconds(5);

    public static Task<HttpResponseMessage> PostMessageAsync(this HttpClient api, Guid channelId, string from, string text, string? externalId = null) =>
        api.PostAsync(new { channelId, from, externalId = externalId ?? NewExternalId(), type = "TEXT", text });

    public static async Task<JsonElement> SendAsync(this HttpClient api, Guid channelId, string from, string text, string? externalId = null) =>
        await AcceptedAsync(await api.PostMessageAsync(channelId, from, text, externalId));

    public static async Task<JsonElement> TapAsync(this HttpClient api, Guid channelId, string from, string buttonId, string title) =>
        await AcceptedAsync(await api.PostAsync(new { channelId, from, externalId = NewExternalId(), type = "BUTTON_REPLY", buttonId, text = title }));

    public static async Task<JsonElement> SendImageAsync(this HttpClient api, Guid channelId, string from, byte[] image) =>
        await AcceptedAsync(await api.PostAsync(new { channelId, from, externalId = NewExternalId(), type = "IMAGE", image }));

    // Waits until every message of the number is answered (docs/testing.md 5) and returns its chat as "IN text" and "OUT text",
    // with the titles of the buttons Qinti sent if asked; a photo without a caption shows as "IN IMAGE".
    public static async Task<string[]> ChatWhenAnsweredAsync(this HttpClient api, Guid channelId, string phone, bool withButtons = false) =>
    [
        .. (await api.MessagesWhenAnsweredAsync(channelId, phone)).Select(m =>
        {
            string text = m.GetProperty("text").GetString() ?? m.GetProperty("kind").GetString()!;
            string buttons = withButtons && m.GetProperty("buttons") is { ValueKind: JsonValueKind.Array } sent
                ? " " + string.Join(' ', sent.EnumerateArray().Select(b => $"[{b.GetProperty("title").GetString()}]"))
                : "";
            return $"{m.GetProperty("direction").GetString()} {text}{buttons}";
        }),
    ];

    // As a person does it: the button with that title in the latest message of the chat that brought it.
    public static async Task<string> ButtonIdAsync(this HttpClient api, Guid channelId, string phone, string title)
    {
        string? id = (await api.MessagesWhenAnsweredAsync(channelId, phone))
            .Reverse()
            .Where(m => m.GetProperty("buttons").ValueKind == JsonValueKind.Array)
            .SelectMany(m => m.GetProperty("buttons").EnumerateArray())
            .Where(b => b.GetProperty("title").GetString() == title)
            .Select(b => b.GetProperty("id").GetString())
            .FirstOrDefault();
        Assert.True(id is not null, $"Qinti did not send {phone} a button [{title}].");
        return id;
    }

    public static async Task<JsonElement[]> MessagesWhenAnsweredAsync(this HttpClient api, Guid channelId, string phone)
    {
        var history = new Uri($"/api/v1/simulator/messages?channelId={channelId}&phone={Uri.EscapeDataString(phone)}", UriKind.Relative);
        DateTime deadline = DateTime.UtcNow + MaxWait;
        while (true)
        {
            JsonElement[] items = [.. (await api.GetFromJsonAsync<JsonElement>(history)).GetProperty("items").EnumerateArray()];
            bool answered = items.All(m => m.GetProperty("status").GetString() != "PENDING");
            if (answered || DateTime.UtcNow > deadline)
            {
                Assert.True(answered, $"The messages were not answered within {MaxWait.TotalSeconds} seconds.");
                return items;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(50));
        }
    }

    private static Task<HttpResponseMessage> PostAsync(this HttpClient api, object message) =>
        api.PostAsJsonAsync(new Uri("/api/v1/simulator/messages", UriKind.Relative), message);

    private static async Task<JsonElement> AcceptedAsync(HttpResponseMessage response)
    {
        using (response)
        {
            string body = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.Accepted, $"Expected 202 but got {response.StatusCode}: {body}");
            return JsonSerializer.Deserialize<JsonElement>(body);
        }
    }

    private static string NewExternalId() => $"sim-{Guid.NewGuid():N}";
}
