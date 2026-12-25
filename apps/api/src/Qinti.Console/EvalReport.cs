using System.Globalization;
using System.Text;

namespace Qinti.ConsoleClient;

internal sealed record ConversationResult(int Number, EvalConversation Conversation, string Phone, ConversationRun Run, Verdict Verdict)
{
    public TimeSpan Duration => Run.Turns.Aggregate(TimeSpan.Zero, (sum, turn) => sum + turn.Wait);

    public int QintiMessages => Run.Turns.Sum(turn => turn.Replies.Count);
}

// The report of a run, in Spanish for whoever reads it: the four measures of docs/testing.md 7 and every conversation
// as its customer saw it.
internal static class EvalReport
{
    private const string Indent = "    ";

    private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es-CO");

    public static string Write(string model, Uri api, string business, DateTimeOffset startedAt, TimeSpan duration, IReadOnlyList<ConversationResult> results)
    {
        var report = new StringBuilder();
        Line(report, $"# Evaluación de {model}");
        Line(report);
        Line(report, $"Corrida del {startedAt.ToString("yyyy-MM-dd 'a las' HH:mm", CultureInfo.InvariantCulture)}, contra {api} y el negocio {business}. Duró {Time(duration)}.");
        Line(report);
        WriteMeasures(report, results);
        Line(report);
        Line(report, "El informe cuenta como invento lo que el pedido trae y el cliente nunca escribió. Lo que Qinti dice en el chat, como un ingrediente o un tiempo de entrega que no existen, se revisa leyendo las conversaciones.");
        Line(report);
        Line(report, "## Resultado por conversación");
        Line(report);
        Line(report, "| # | Conversación | Resultado | Mensajes del cliente y de Qinti | Duración |");
        Line(report, "|---|---|---|---|---|");
        foreach (ConversationResult result in results)
        {
            Line(report, $"| {result.Number} | {result.Conversation.Title} | {Outcome(result.Verdict)} | {result.Run.Turns.Count} y {result.QintiMessages} | {Time(result.Duration)} |");
        }

        Line(report);
        Line(report, "## Conversaciones");
        foreach (ConversationResult result in results)
        {
            Line(report);
            WriteConversation(report, result);
        }

        return report.ToString();
    }

    public static string Outcome(Verdict verdict) =>
        verdict.IsCorrect
            ? $"Correcto, pedido #{verdict.OrderNumber}"
            : $"Falla: {string.Join(' ', [.. verdict.Problems, .. verdict.Inventions.Select(invention => $"Invento: {invention}")])}";

    public static string Time(TimeSpan time) => time switch
    {
        { TotalMinutes: < 1 } => $"{time.TotalSeconds.ToString("0", Spanish)} s",
        { TotalHours: < 1 } => $"{time.Minutes} min {time.Seconds} s",
        _ => $"{(int)time.TotalHours} h {time.Minutes} min",
    };

    private static void WriteMeasures(StringBuilder report, IReadOnlyList<ConversationResult> results)
    {
        ConversationResult[] correct = [.. results.Where(result => result.Verdict.IsCorrect)];
        string messages = correct.Length == 0
            ? "Sin pedidos correctos"
            : $"{Decimal(correct.Average(result => result.Run.Turns.Count))} del cliente y {Decimal(correct.Average(result => result.QintiMessages))} de Qinti";
        Line(report, "| Medida | Resultado |");
        Line(report, "|---|---|");
        Line(report, $"| Pedidos correctos | {correct.Length} de {results.Count} |");
        Line(report, $"| Inventos en el pedido | {results.Sum(result => result.Verdict.Inventions.Count)} |");
        Line(report, $"| Mensajes por pedido correcto | {messages} |");
        Line(report, $"| Respuesta a un texto | {Waits(results, turn => turn.Step.Kind == StepKind.Say)} |");
        Line(report, $"| Respuesta a un botón o una foto | {Waits(results, turn => turn.Step.Kind != StepKind.Say)} |");
    }

    private static string Waits(IReadOnlyList<ConversationResult> results, Func<Turn, bool> kind)
    {
        double[] seconds = [.. results.SelectMany(result => result.Run.Turns).Where(kind).Select(turn => turn.Wait.TotalSeconds).Order()];
        return seconds.Length == 0
            ? "Sin mensajes"
            : $"mediana de {Seconds(seconds[seconds.Length / 2])}; entre {Seconds(seconds[0])} y {Seconds(seconds[^1])}";
    }

    private static void WriteConversation(StringBuilder report, ConversationResult result)
    {
        Line(report, $"### {result.Number}. {result.Conversation.Title}");
        Line(report);
        Line(report, result.Verdict.IsCorrect ? $"Cliente {result.Phone}. Correcto, pedido #{result.Verdict.OrderNumber}." : $"Cliente {result.Phone}. Falla:");
        if (!result.Verdict.IsCorrect)
        {
            Line(report);
            foreach (string problem in result.Verdict.Problems)
            {
                Line(report, $"- {problem}");
            }

            foreach (string invention in result.Verdict.Inventions)
            {
                Line(report, $"- Invento: {invention}");
            }
        }

        Line(report);
        Line(report, "```text");
        foreach (Turn turn in result.Run.Turns)
        {
            WriteTurn(report, turn);
        }

        Line(report, "```");
    }

    private static void WriteTurn(StringBuilder report, Turn turn)
    {
        Line(report, turn.Step.Kind switch
        {
            StepKind.Say => $"Cliente: {turn.Step.Say}",
            StepKind.Tap => $"Cliente: [{turn.Step.Tap}]",
            _ => $"Cliente: (foto: {turn.Step.Photo})",
        });
        string wait = $"Qinti ({Seconds(turn.Wait.TotalSeconds)})";
        if (turn.Replies.Count == 0)
        {
            Line(report, $"{wait}: (no respondió)");
        }

        for (int i = 0; i < turn.Replies.Count; i++)
        {
            ChatMessage reply = turn.Replies[i];
            Line(report, $"{(i == 0 ? wait : "Qinti")}: {reply.Text?.ReplaceLineEndings($"\n{Indent}")}");
            if (reply.Buttons is { } buttons)
            {
                Line(report, Indent + string.Join(' ', buttons.Select(button => $"[{button.Title}]")));
            }
        }
    }

    private static string Seconds(double seconds) => $"{seconds.ToString("0.0", Spanish)} s";

    private static string Decimal(double value) => value.ToString("0.0", Spanish);

    private static void Line(StringBuilder report, string text = "") => report.Append(text).Append('\n');
}
