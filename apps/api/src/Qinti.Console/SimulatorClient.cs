using System.Net.Http.Json;
using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace Qinti.ConsoleClient;

// The simulator's endpoints, the same ones the web simulator uses (docs/architecture.md 8).
internal sealed class SimulatorClient(Uri baseAddress) : IDisposable
{
    public static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    // No timeout on the client: the stream stays open while the console runs.
    private readonly HttpClient _http = new() { BaseAddress = baseAddress, Timeout = Timeout.InfiniteTimeSpan };

    public async Task<IReadOnlyList<TestChannel>> ListChannelsAsync()
    {
        using var timeout = new CancellationTokenSource(RequestTimeout);
        ChannelList? channels = await _http.GetFromJsonAsync<ChannelList>(new Uri("api/v1/simulator/channels", UriKind.Relative), Json, timeout.Token);
        return channels?.Items ?? [];
    }

    // Each one returns null when the message was accepted, or what the API objected.
    public Task<string?> SendTextAsync(Guid channelId, string from, string text) => SendAsync(channelId, from, "TEXT", null, text, null);

    public Task<string?> TapAsync(Guid channelId, string from, OutboundButton button) =>
        SendAsync(channelId, from, "BUTTON_REPLY", button.Id, button.Title, null);

    public Task<string?> SendImageAsync(Guid channelId, string from, byte[] image) => SendAsync(channelId, from, "IMAGE", null, null, image);

    private async Task<string?> SendAsync(Guid channelId, string from, string type, string? buttonId, string? text, byte[]? image)
    {
        using var timeout = new CancellationTokenSource(RequestTimeout);
        var message = new { channelId, from, externalId = $"console-{Guid.NewGuid():N}", type, buttonId, text, image };
        using HttpResponseMessage response = await _http.PostAsJsonAsync(new Uri("api/v1/simulator/messages", UriKind.Relative), message, Json, timeout.Token);
        if (response.IsSuccessStatusCode)
        {
            return null;
        }

        Problem? problem = await response.Content.ReadFromJsonAsync<Problem>(Json, timeout.Token);
        return problem?.Errors?.Values.SelectMany(errors => errors).FirstOrDefault() ?? problem?.Detail ?? $"La API respondió {(int)response.StatusCode}.";
    }

    public async IAsyncEnumerable<(string EventId, OutboundMessage Message)> StreamAsync(
        Guid channelId, string phone, string? lastEventId, [EnumeratorCancellation] CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri($"api/v1/simulator/stream?channelId={channelId}&phone={Uri.EscapeDataString(phone)}", UriKind.Relative));
        if (lastEventId is not null)
        {
            request.Headers.Add("Last-Event-ID", lastEventId);
        }

        using HttpResponseMessage response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        await using Stream body = await response.Content.ReadAsStreamAsync(ct);
        var parser = SseParser.Create(body, (_, data) => JsonSerializer.Deserialize<OutboundMessage>(data, Json)!);
        await foreach (SseItem<OutboundMessage> item in parser.EnumerateAsync(ct))
        {
            yield return (parser.LastEventId, item.Data);
        }
    }

    public void Dispose() => _http.Dispose();
}
