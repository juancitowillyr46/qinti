using System.Diagnostics;

namespace Qinti.ConsoleClient;

internal sealed record Turn(EvalStep Step, IReadOnlyList<ChatMessage> Replies, TimeSpan Wait);

// Stopped says why the conversation ended before its last step.
internal sealed record ConversationRun(IReadOnlyList<Turn> Turns, string? Stopped);

// Writes each step as the customer and, like a person, waits for the answer before the next one. The answer is complete
// when the API marks the message as processed, because it saves the replies at the same time.
internal sealed class ConversationRunner(SimulatorClient simulator, Guid channelId)
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan MaxWait = TimeSpan.FromMinutes(15);

    // A PNG of one pixel: the agent takes any JPEG or PNG as the receipt of a transfer and never reads it (decision 13).
    private static readonly byte[] Receipt = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNkYAAAAAYAAjCB0C8AAAAASUVORK5CYII=");

    public async Task<ConversationRun> RunAsync(EvalConversation conversation, string phone)
    {
        List<Turn> turns = [];
        IReadOnlyList<OutboundButton>? buttons = null;
        foreach (EvalStep step in conversation.Steps)
        {
            OutboundButton? button = step.Tap is { } title ? buttons?.FirstOrDefault(b => b.Title == title) : null;
            if (step.Kind == StepKind.Tap && button is null)
            {
                return new ConversationRun(turns, $"Qinti no ofreció el botón [{step.Tap}].");
            }

            long start = Stopwatch.GetTimestamp();
            SendOutcome sent = await SendAsync(step, phone, button);
            if (sent.MessageId is not { } messageId)
            {
                return new ConversationRun(turns, $"La API no aceptó el mensaje: {sent.Objection}");
            }

            if (await RepliesToAsync(messageId, phone) is not { } replies)
            {
                return new ConversationRun(turns, $"Qinti no respondió en {MaxWait.TotalMinutes} minutos.");
            }

            turns.Add(new Turn(step, replies, Stopwatch.GetElapsedTime(start)));
            buttons = replies.LastOrDefault(reply => reply.Buttons is not null)?.Buttons ?? buttons;
        }

        return new ConversationRun(turns, Stopped: null);
    }

    private Task<SendOutcome> SendAsync(EvalStep step, string phone, OutboundButton? button) => step.Kind switch
    {
        StepKind.Say => simulator.SendTextAsync(channelId, phone, step.Say!),
        StepKind.Tap => simulator.TapAsync(channelId, phone, button!),
        _ => simulator.SendImageAsync(channelId, phone, Receipt),
    };

    // Null when Qinti took longer than MaxWait.
    private async Task<IReadOnlyList<ChatMessage>?> RepliesToAsync(Guid messageId, string phone)
    {
        long start = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(start) < MaxWait)
        {
            IReadOnlyList<ChatMessage> chat = await simulator.ListMessagesAsync(channelId, phone);
            if (chat.FirstOrDefault(m => m.Id == messageId) is { IsPending: false })
            {
                return [.. chat.SkipWhile(m => m.Id != messageId).Skip(1).Where(m => m.IsFromQinti)];
            }

            await Task.Delay(PollInterval);
        }

        return null;
    }
}
