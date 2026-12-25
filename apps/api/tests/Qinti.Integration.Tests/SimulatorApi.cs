using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Qinti.Integration.Tests;

// The simulator's endpoints as the tests use them: they read the history, never the SSE stream (docs/testing.md 4).
internal static class SimulatorApi
{
    private static readonly TimeSpan MaxWait = TimeSpan.FromSeconds(5);

    public static Task<HttpResponseMessage> PostMessageAsync(this HttpClient api, Guid channelId, string from, string text, string? externalId = null) =>
        api.PostAsJsonAsync(new Uri("/api/v1/simulator/messages", UriKind.Relative), new
        {
            channelId,
            from,
            externalId = externalId ?? $"sim-{Guid.NewGuid():N}",
            type = "TEXT",
            buttonId = (string?)null,
            text,
        });

    public static async Task<JsonElement> SendAsync(this HttpClient api, Guid channelId, string from, string text, string? externalId = null)
    {
        using HttpResponseMessage response = await api.PostMessageAsync(channelId, from, text, externalId);
        string body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Accepted, $"Expected 202 but got {response.StatusCode}: {body}");
        return JsonSerializer.Deserialize<JsonElement>(body);
    }

    // Waits until every message of the number is answered (docs/testing.md 5) and returns its chat as "IN text" and "OUT text".
    public static async Task<string[]> ChatWhenAnsweredAsync(this HttpClient api, Guid channelId, string phone) =>
        [.. (await api.MessagesWhenAnsweredAsync(channelId, phone)).Select(m => $"{m.GetProperty("direction").GetString()} {m.GetProperty("text").GetString()}")];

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
}
