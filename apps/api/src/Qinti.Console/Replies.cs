namespace Qinti.ConsoleClient;

// Prints what Qinti sends to the current number and keeps the buttons of the last message that brought them, which can
// still be tapped, as in a chat. On changing to a number it first prints what Qinti sent that number since it last
// wrote, as a chat shows what came while it was closed: the comanda that reached the cashier while the console wrote as
// Sofía. If the stream drops (the API restarted), it reconnects on its own and, like a browser's EventSource, sends
// the id of the last event so the API sends again what was missed.
internal sealed class Replies(SimulatorClient simulator) : IAsyncDisposable
{
    private static readonly TimeSpan ReconnectDelay = TimeSpan.FromSeconds(2);
    private const string Indent = "       ";

    private CancellationTokenSource _listening = new();
    private Task _reading = Task.CompletedTask;
    private volatile IReadOnlyList<OutboundButton>? _buttons;

    // The button at that position, counted from 1 as they are printed.
    public OutboundButton? Button(int position) =>
        _buttons is { } buttons && position >= 1 && position <= buttons.Count ? buttons[position - 1] : null;

    public async Task ListenToAsync(Guid channelId, string phone)
    {
        await StopAsync();
        _buttons = null;
        _listening = new CancellationTokenSource();
        CancellationToken ct = _listening.Token;
        _reading = Task.Run(() => ReadAsync(channelId, phone, ct), CancellationToken.None);
    }

    public async ValueTask DisposeAsync() => await StopAsync();

    private async Task StopAsync()
    {
        await _listening.CancelAsync();
        await _reading.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        _listening.Dispose();
    }

    private async Task ReadAsync(Guid channelId, string phone, CancellationToken ct)
    {
        string? lastEventId = null;
        bool caughtUp = false;
        bool toldTheConnectionDropped = false;
        while (!ct.IsCancellationRequested)
        {
            try
            {
                if (!caughtUp)
                {
                    lastEventId = await CatchUpAsync(channelId, phone, ct);
                    caughtUp = true;
                }

                await foreach ((string eventId, OutboundMessage message) in simulator.StreamAsync(channelId, phone, lastEventId, ct))
                {
                    lastEventId = eventId;
                    toldTheConnectionDropped = false;
                    Print(message.Text, message.Buttons, message.List);
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex) when (ex is HttpRequestException or IOException or TaskCanceledException)
            {
                // The API is off, restarting or too slow: it is tried again below.
            }

            if (!toldTheConnectionDropped && !ct.IsCancellationRequested)
            {
                Console.WriteLine("(Se cortó la conexión con la API. La consola se reconecta sola cuando vuelva).");
                toldTheConnectionDropped = true;
            }

            await Task.Delay(ReconnectDelay, ct).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    // The stream then starts after the last of them, so nothing that arrives meanwhile is lost.
    private async Task<string?> CatchUpAsync(Guid channelId, string phone, CancellationToken ct)
    {
        IReadOnlyList<ChatMessage> chat = await simulator.ListMessagesAsync(channelId, phone, ct);
        foreach (ChatMessage message in chat.Reverse().TakeWhile(m => m.IsFromQinti).Reverse())
        {
            Print(message.Text ?? "", message.Buttons, message.List);
        }

        _buttons = chat.LastOrDefault(m => m.IsFromQinti && m.Buttons is not null)?.Buttons;
        return chat.LastOrDefault(m => m.IsFromQinti)?.Id.ToString();
    }

    private void Print(string text, IReadOnlyList<OutboundButton>? buttons, OutboundList? list)
    {
        Console.WriteLine($"Qinti: {text}");
        if (buttons is not null)
        {
            _buttons = buttons;
            Console.WriteLine(Indent + string.Join(' ', buttons.Select((button, i) => $"[{i + 1}. {button.Title}]")));
        }

        if (list is not null)
        {
            Console.WriteLine($"{Indent}{list.Button}:");
            foreach (ListRow row in list.Rows)
            {
                Console.WriteLine(row.Description is null ? $"{Indent}- {row.Title}" : $"{Indent}- {row.Title}: {row.Description}");
            }
        }
    }
}
