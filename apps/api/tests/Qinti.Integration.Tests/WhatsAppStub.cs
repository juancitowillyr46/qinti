using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Qinti.Integration.Tests;

// Meta's WhatsApp Cloud API in the tests: every HttpClient of the API ends here (ApiFactory), so no test reaches Meta.
// It keeps what Qinti sends and accepts it, unless a test asked it to fail first.
public sealed class WhatsAppStub : HttpMessageHandler
{
    private static readonly TimeSpan MaxWait = TimeSpan.FromSeconds(5);

    private readonly ConcurrentQueue<SentMessage> _sent = new();
    private readonly ConcurrentDictionary<(string From, string To), ConcurrentQueue<HttpStatusCode?>> _failures = new();
    private readonly ConcurrentDictionary<(string From, string To), int> _attempts = new();

    // The next sends from the business's number to the phone fail in this order: null drops the connection, as a cut in
    // the network does; a status is Meta's answer.
    public void FailNext(TestBusiness business, string phone, params HttpStatusCode?[] failures)
    {
        ArgumentNullException.ThrowIfNull(business);
        _failures[(business.WhatsAppPhoneNumberId, phone)] = new ConcurrentQueue<HttpStatusCode?>(failures);
    }

    // Every send from the business's number to the phone, the failed ones included.
    public int AttemptsTo(TestBusiness business, string phone)
    {
        ArgumentNullException.ThrowIfNull(business);
        return _attempts.GetValueOrDefault((business.WhatsAppPhoneNumberId, phone));
    }

    // A message goes out after its answer is saved: waits until the business's number has sent that many to the phone.
    public async Task<SentMessage[]> SentToAsync(TestBusiness business, string phone, int count)
    {
        ArgumentNullException.ThrowIfNull(business);
        DateTime deadline = DateTime.UtcNow + MaxWait;
        while (true)
        {
            SentMessage[] sent = [.. _sent.Where(m => m.From == business.WhatsAppPhoneNumberId && m.To == phone)];
            if (sent.Length >= count || DateTime.UtcNow > deadline)
            {
                Assert.True(sent.Length == count, $"Qinti sent {sent.Length} WhatsApp messages to {phone} instead of {count}.");
                return sent;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(50));
        }
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        JsonElement body = await request.Content!.ReadFromJsonAsync<JsonElement>(cancellationToken);
        var message = SentMessage.Of(request, body);
        _attempts.AddOrUpdate((message.From, message.To), 1, (_, count) => count + 1);
        if (_failures.TryGetValue((message.From, message.To), out ConcurrentQueue<HttpStatusCode?>? failures) && failures.TryDequeue(out HttpStatusCode? failure))
        {
            return failure is { } status
                ? new HttpResponseMessage(status) { Content = JsonContent.Create(new { error = new { code = 131000, message = "Something went wrong" } }) }
                : throw new HttpRequestException("An existing connection was forcibly closed by the remote host.");
        }

        _sent.Enqueue(message);
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { messages = new[] { new { id = $"wamid.{Guid.NewGuid():N}" } } }) };
    }
}

// What Qinti sent to POST /{phone-number-id}/messages: from which number of the business, with which token, and the
// message as the person reads it, "text [Button]".
public sealed record SentMessage(string From, string? Token, string To, string Line, JsonElement Body)
{
    internal static SentMessage Of(HttpRequestMessage request, JsonElement body)
    {
        string[] path = request.RequestUri!.AbsolutePath.Split('/');
        string to = "+" + body.GetProperty("to").GetString();
        return new SentMessage(path[^2], request.Headers.Authorization?.Parameter, to, LineOf(body), body);
    }

    public string ButtonId(string title) =>
        ButtonsOf(Body).Select(b => b.GetProperty("reply")).Single(reply => reply.GetProperty("title").GetString() == title).GetProperty("id").GetString()!;

    private static string LineOf(JsonElement body)
    {
        if (body.GetProperty("type").GetString() == "text")
        {
            return body.GetProperty("text").GetProperty("body").GetString()!;
        }

        JsonElement interactive = body.GetProperty("interactive");
        string buttons = string.Concat(ButtonsOf(body).Select(b => $" [{b.GetProperty("reply").GetProperty("title").GetString()}]"));
        return interactive.GetProperty("body").GetProperty("text").GetString() + buttons;
    }

    private static JsonElement[] ButtonsOf(JsonElement body) =>
        body.GetProperty("interactive").GetProperty("action").TryGetProperty("buttons", out JsonElement buttons) ? [.. buttons.EnumerateArray()] : [];
}
