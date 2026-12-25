using System.Diagnostics;
using System.Globalization;

namespace Qinti.ConsoleClient;

// The console's evaluation mode (docs/testing.md 7): the conversations of apps/api/evals, one after another, as
// fictitious customers of a test business, and the report next to them. Every run starts from a clean database, so that
// two runs can be compared.
internal static class Evaluation
{
    private const string Folder = "apps/api/evals";

    public static async Task<int> RunAsync(SimulatorClient simulator, IReadOnlyList<TestChannel> channels, string model, Uri api)
    {
        string file = Path.Combine(Folder, "conversations.json");
        if (!File.Exists(file))
        {
            Console.WriteLine($"No se encontró {file}. Corra la consola desde la raíz del repositorio.");
            return 1;
        }

        EvalSet set = await EvalSet.ReadAsync(file);
        if (channels.FirstOrDefault(c => c.BusinessName == set.Business) is not { } channel)
        {
            Console.WriteLine($"No está el negocio de prueba {set.Business}. Cárguelo con: corepack pnpm db:reset");
            return 1;
        }

        string[] phones = [.. Enumerable.Range(1, set.Conversations.Count).Select(PhoneOf)];
        foreach (string phone in phones)
        {
            if ((await simulator.ListMessagesAsync(channel.ChannelId, phone)).Count > 0)
            {
                Console.WriteLine("Hay conversaciones de una corrida anterior. Deje la base como nueva con: corepack pnpm db:reset");
                return 1;
            }
        }

        Console.WriteLine($"Evaluación de {model}: {set.Conversations.Count} conversaciones con {set.Business}. Con Ollama en el procesador tarda cerca de una hora.");
        var runner = new ConversationRunner(simulator, channel.ChannelId);
        DateTimeOffset startedAt = DateTimeOffset.Now;
        long start = Stopwatch.GetTimestamp();
        List<ConversationResult> results = [];
        for (int i = 0; i < set.Conversations.Count; i++)
        {
            EvalConversation conversation = set.Conversations[i];
            Console.WriteLine($"{i + 1}/{set.Conversations.Count}. {conversation.Title}");
            ConversationRun run = await runner.RunAsync(conversation, phones[i]);
            var result = new ConversationResult(i + 1, conversation, phones[i], run, Judge.Of(conversation, run));
            results.Add(result);
            Console.WriteLine($"    {EvalReport.Outcome(result.Verdict)} ({EvalReport.Time(result.Duration)})");
        }

        string path = Path.Combine(Folder, "reports", $"{startedAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}-{FileNameOf(model)}.md");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path, EvalReport.Write(model, api, set.Business, startedAt, Stopwatch.GetElapsedTime(start), results));
        Console.WriteLine($"Pedidos correctos: {results.Count(result => result.Verdict.IsCorrect)} de {results.Count}. Informe: {path}");
        return 0;
    }

    // Fictitious numbers, one per conversation: +573000000201 is the first one's.
    private static string PhoneOf(int number) => $"+5730000002{number:D2}";

    // "qwen2.5:7b" is saved as "qwen2-5-7b": file names go in lowercase and with hyphens (CLAUDE.md).
    private static string FileNameOf(string model) => string.Concat(model.ToLowerInvariant().Select(c => char.IsAsciiLetterOrDigit(c) ? c : '-'));
}
