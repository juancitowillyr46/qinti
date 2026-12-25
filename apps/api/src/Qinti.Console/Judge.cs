using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Qinti.ConsoleClient;

// OrderNumber is the number of the order once in preparation. An invention is something in the order that the customer
// never wrote: a dish, a note, the modality, a name or a number of the address (docs/testing.md 7).
internal sealed record Verdict(int? OrderNumber, IReadOnlyList<string> Problems, IReadOnlyList<string> Inventions)
{
    public bool IsCorrect => OrderNumber is not null && Problems.Count == 0 && Inventions.Count == 0;
}

// Compares how a conversation ended with the order it had to end with. It shares no code with the agent on purpose:
// a mistake of the agent must not hide in its own judge.
internal static partial class Judge
{
    // Every lunch has them, so they name no dish.
    private static readonly HashSet<string> LunchWords = new(StringComparer.Ordinal) { "almuerzo", "del", "dia", "con" };

    // Beginnings of the words with which the conversations ask for a delivery ("que me lo lleven", "a la Calle 45") or a pickup.
    private static readonly Dictionary<Modality, string[]> ModalityStems = new()
    {
        [Modality.Delivery] = ["domicili", "llev", "mand", "calle", "carrera", "cra", "diagonal", "transversal"],
        [Modality.Pickup] = ["recog", "paso"],
    };

    public static Verdict Of(EvalConversation conversation, ConversationRun run)
    {
        int? number = OrderNumber(run);
        List<string> problems = run.Stopped is { } stopped ? [stopped] : number is null ? ["El pedido no quedó en preparación."] : [];
        if (PaidSummary(run) is not { } summary)
        {
            return new Verdict(number, problems, []);
        }

        var paid = PaidOrder.Read(summary);
        problems.AddRange(Differences(conversation.Order, paid));
        string[] said = [.. run.Turns.Select(turn => turn.Step.Say).OfType<string>().SelectMany(Words)];
        return new Verdict(number, problems, Inventions(paid, said));
    }

    private static string[] Words(string text)
    {
        var plain = new StringBuilder(text.Length);
        foreach (char c in text.ToLowerInvariant().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                plain.Append(char.IsLetterOrDigit(c) ? c : ' ');
            }
        }

        return [.. plain.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Singular)];
    }

    private static string Singular(string word) => word.Length > 3 && word.EndsWith('s') ? word[..^1] : word;

    private static int? OrderNumber(ConversationRun run) =>
        run.Turns.SelectMany(turn => turn.Replies).Select(reply => InPreparation().Match(reply.Text ?? "")).LastOrDefault(match => match.Success) is { } placed
            ? int.Parse(placed.Groups["number"].Value, CultureInfo.InvariantCulture)
            : null;

    [GeneratedRegex(@"Su pedido #(?<number>\d+) ya está en preparación", RegexOptions.CultureInvariant)]
    private static partial Regex InPreparation();

    // The last summary before the payment button was tapped: the one the customer paid.
    private static string? PaidSummary(ConversationRun run)
    {
        Turn? tap = run.Turns.LastOrDefault(turn => turn.Step.Kind == StepKind.Tap);
        return tap is null ? null : run.Turns.TakeWhile(turn => !ReferenceEquals(turn, tap)).SelectMany(turn => turn.Replies).LastOrDefault(PaidOrder.IsSummary)?.Text;
    }

    private static IEnumerable<string> Differences(ExpectedOrder expected, PaidOrder paid)
    {
        foreach (ExpectedItem item in expected.Items)
        {
            if (paid.Items.FirstOrDefault(line => line.Dish == item.Dish) is not { } line)
            {
                yield return $"Falta {item.Quantity} x {item.Dish}.";
                continue;
            }

            if (line.Quantity != item.Quantity)
            {
                yield return $"{item.Dish}: {line.Quantity} en vez de {item.Quantity}.";
            }

            if (!SameNotes(item.Notes, line.Notes))
            {
                yield return $"{item.Dish}: nota {Quoted(line.Notes)} en vez de {Quoted(item.Notes)}.";
            }
        }

        foreach (PaidItem extra in paid.Items.Where(line => expected.Items.All(item => item.Dish != line.Dish)))
        {
            yield return $"Sobra {extra.Quantity} x {extra.Dish}.";
        }

        if (paid.Modality != expected.Modality)
        {
            yield return expected.Modality == Modality.Delivery ? "Quedó para recoger y era a domicilio." : "Quedó a domicilio y era para recoger.";
        }

        if (!Words(paid.Name).SequenceEqual(Words(expected.Name)))
        {
            yield return $"Nombre {Quoted(paid.Name)}; se esperaba {Quoted(expected.Name)}.";
        }

        if (expected.Address is { } address && !Numbers(paid.Address ?? "").SequenceEqual(Numbers(address)))
        {
            yield return $"Dirección {Quoted(paid.Address)}; se esperaba {Quoted(address)}.";
        }

        if (paid.Total != expected.Total)
        {
            yield return $"Total {paid.Total}; se esperaba {expected.Total}.";
        }
    }

    // The words that were asked for must be in the note; the order of the words may change.
    private static bool SameNotes(string? expected, string? paid) =>
        expected is null || paid is null ? expected == paid : Words(expected).All(Words(paid).Contains);

    private static List<string> Inventions(PaidOrder paid, string[] said)
    {
        List<string> inventions = [];
        foreach (PaidItem item in paid.Items)
        {
            if (!Words(item.Dish).Where(word => !LunchWords.Contains(word)).Any(said.Contains))
            {
                inventions.Add($"{item.Quantity} x {item.Dish}: el cliente no lo pidió.");
            }

            if (item.Notes is { } notes && !Words(notes).All(said.Contains))
            {
                inventions.Add($"Nota {Quoted(notes)}: el cliente no la dijo.");
            }
        }

        if (!said.Any(word => ModalityStems[paid.Modality].Any(stem => word.StartsWith(stem, StringComparison.Ordinal))))
        {
            inventions.Add(paid.Modality == Modality.Delivery ? "A domicilio: el cliente no lo pidió." : "Para recoger: el cliente no lo pidió.");
        }

        if (!Words(paid.Name).All(said.Contains))
        {
            inventions.Add($"Nombre {Quoted(paid.Name)}: el cliente no lo dijo.");
        }

        if (paid.Address is { } address && !Numbers(address).All(said.Contains))
        {
            inventions.Add($"Dirección {Quoted(address)}: el cliente no dio esos números.");
        }

        return inventions;
    }

    // "Cra 12 #25-14" -> 12, 25, 14: the numbers decide the address, whether the street is written Cra or Carrera.
    private static IEnumerable<string> Numbers(string address) => Words(address).Where(word => word.All(char.IsAsciiDigit));

    private static string Quoted(string? text) => text is null ? "ninguna" : $"«{text}»";
}
