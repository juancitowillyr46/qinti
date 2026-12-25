using System.Collections.Concurrent;
using Microsoft.Extensions.AI;

namespace Qinti.Integration.Tests;

// The model of the tests (docs/testing.md 3), like the POC's: it answers with each test's script, so no test needs Ollama.
public sealed class ScriptedChatClient : IChatClient
{
    private readonly ConcurrentQueue<ChatMessage> _script = new();

    public int Remaining => _script.Count;

    public void Reset() => _script.Clear();

    public ScriptedChatClient Says(string text) => Then(new ChatMessage(ChatRole.Assistant, text));

    public ScriptedChatClient Calls(params (string Name, object Arguments)[] calls) =>
        Then(new ChatMessage(ChatRole.Assistant, [.. calls.Select(ToContent)]));

    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        _script.TryDequeue(out ChatMessage? answer)
            ? Task.FromResult(new ChatResponse(answer))
            : throw new InvalidOperationException("The test's script has no more answers for the model.");

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }

    private ScriptedChatClient Then(ChatMessage answer)
    {
        _script.Enqueue(answer);
        return this;
    }

    private static FunctionCallContent ToContent((string Name, object Arguments) call) =>
        new(Guid.NewGuid().ToString(), call.Name, call.Arguments.GetType().GetProperties().ToDictionary(p => p.Name, p => p.GetValue(call.Arguments)));
}
