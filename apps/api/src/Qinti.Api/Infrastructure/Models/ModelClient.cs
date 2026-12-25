using System.Diagnostics;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using OllamaSharp;
using OllamaSharp.Models;

namespace Qinti.Api.Infrastructure.Models;

internal sealed record ModelAnswer(ChatResponse Response, string Model, TimeSpan Elapsed);

// One call to the configured model with its limits. A failure throws: the worker retries the message, and after
// three attempts the person is asked to repeat it. The logs carry no text of the conversation (Ley 1581).
internal sealed partial class ModelClient(IChatClient client, IOptions<ModelOptions> options, ILogger<ModelClient> logger)
{
    public async Task<ModelAnswer> AskAsync(IEnumerable<ChatMessage> messages, IList<AITool> tools, CancellationToken ct)
    {
        ModelOptions model = options.Value;
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(TimeSpan.FromSeconds(model.TimeoutSeconds));
        long start = Stopwatch.GetTimestamp();
        try
        {
            ChatResponse response = await client.GetResponseAsync(messages, ToChatOptions(model, tools), limit.Token);
            TimeSpan elapsed = Stopwatch.GetElapsedTime(start);
            LogCall(logger, model.Name, elapsed.TotalSeconds, response.Usage?.InputTokenCount, response.Usage?.OutputTokenCount);
            return new ModelAnswer(response, model.Name, elapsed);
        }
        catch (OperationCanceledException ex) when (!ct.IsCancellationRequested)
        {
            throw new TimeoutException($"Model {model.Name} did not answer in {model.TimeoutSeconds} s.", ex);
        }
    }

    private static ChatOptions ToChatOptions(ModelOptions model, IList<AITool> tools)
    {
        var options = new ChatOptions { Temperature = model.Temperature, MaxOutputTokens = model.MaxOutputTokens, Tools = tools };
        options.AddOllamaOption(OllamaOption.NumCtx, model.ContextTokens);
        options.AdditionalProperties!["keep_alive"] = model.KeepAlive;
        options.AdditionalProperties["think"] = model.Think;
        return options;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Model {Model} answered in {ElapsedSeconds:0.0} s ({InputTokens} tokens in, {OutputTokens} out)")]
    private static partial void LogCall(ILogger logger, string model, double elapsedSeconds, long? inputTokens, long? outputTokens);
}
