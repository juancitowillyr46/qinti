using System.Net.Http.Json;
using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace Qinti.ConsoleClient;

// The id of the message the API accepted, or what it objected.
internal sealed record SendOutcome(Guid? MessageId, string? Objection);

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

    public async Task<IReadOnlyList<ChatMessage>> ListMessagesAsync(Guid channelId, string phone, CancellationToken ct = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(RequestTimeout);
        MessageList? chat = await _http.GetFromJsonAsync<MessageList>(ChatUri("messages", channelId, phone), Json, timeout.Token);
        return chat?.Items ?? [];
    }

    public Task<SendOutcome> SendTextAsync(Guid channelId, string from, string text) => SendAsync(channelId, from, "TEXT", null, text, null);

    public Task<SendOutcome> TapAsync(Guid channelId, string from, OutboundButton button) =>
        SendAsync(channelId, from, "BUTTON_REPLY", button.Id, button.Title, null);

    public Task<SendOutcome> SendImageAsync(Guid channelId, string from, byte[] image) => SendAsync(channelId, from, "IMAGE", null, null, image);

    private async Task<SendOutcome> SendAsync(Guid channelId, string from, string type, string? buttonId, string? text, byte[]? image)
    {
        using var timeout = new CancellationTokenSource(RequestTimeout);
        var message = new { channelId, from, externalId = $"console-{Guid.NewGuid():N}", type, buttonId, text, image };
        using HttpResponseMessage response = await _http.PostAsJsonAsync(new Uri("api/v1/simulator/messages", UriKind.Relative), message, Json, timeout.Token);
        if (response.IsSuccessStatusCode)
        {
            SentMessage? sent = await response.Content.ReadFromJsonAsync<SentMessage>(Json, timeout.Token);
            return new SendOutcome(sent!.MessageId, Objection: null);
        }

        Problem? problem = await response.Content.ReadFromJsonAsync<Problem>(Json, timeout.Token);
        string objection = problem?.Errors?.Values.SelectMany(errors => errors).FirstOrDefault() ?? problem?.Detail ?? $"La API respondió {(int)response.StatusCode}.";
        return new SendOutcome(MessageId: null, objection);
    }

    public async IAsyncEnumerable<(string EventId, OutboundMessage Message)> StreamAsync(
        Guid channelId, string phone, string? lastEventId, [EnumeratorCancellation] CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, ChatUri("stream", channelId, phone));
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

    private static Uri ChatUri(string endpoint, Guid channelId, string phone) =>
        new($"api/v1/simulator/{endpoint}?channelId={channelId}&phone={Uri.EscapeDataString(phone)}", UriKind.Relative);
}
