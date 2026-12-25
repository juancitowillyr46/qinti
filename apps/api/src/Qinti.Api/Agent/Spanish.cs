using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Qinti.Api.Agent;

// How the agent writes and compares the customer's Spanish, as in the POC. Word lists are written as Words returns them.
internal static partial class Spanish
{
    private static readonly NumberFormatInfo Pesos = new() { NumberGroupSeparator = ".", NumberDecimalSeparator = ",", NumberDecimalDigits = 0 };

    private static readonly HashSet<string> GreetingWords = new(StringComparer.Ordinal)
    {
        "hola", "ola", "holi", "buena", "bueno", "buen", "tarde", "dia", "noche", "saludo",
    };

    private static readonly HashSet<string> GreetingNeutralWords = new(StringComparer.Ordinal)
    {
        "que", "tal", "como", "esta", "estan", "muy", "y", "a", "todo", "usted", "senor", "senora", "senorita", "don", "dona",
        "vecino", "vecina", "amigo", "amiga", "joven",
    };

    private static readonly HashSet<string> CancelWords = new(StringComparer.Ordinal)
    {
        "cancela", "cancelar", "cancelalo", "cancele", "cancelelo", "cancelo", "anula", "anular", "anulalo", "anule", "anulelo",
    };

    private static readonly HashSet<string> CancelNeutralWords = new(StringComparer.Ordinal)
    {
        "lo", "el", "mi", "pedido", "por", "favor", "gracia", "todo", "quiero", "mejor", "ya", "entonce",
    };

    private static readonly HashSet<string> StatusWords = new(StringComparer.Ordinal)
    {
        "va", "viene", "vienen", "sale", "salio", "listo", "lista", "demora", "demoran", "falta", "llega", "camino", "estado", "paso", "pasa", "tiempo",
    };

    private static readonly HashSet<string> StatusNeutralWords = new(StringComparer.Ordinal)
    {
        "mi", "mis", "el", "la", "lo", "pedido", "domicilio", "orden", "ya", "donde", "cuanto", "por", "favor", "gracia", "porfa", "se", "le", "me",
        "en", "para", "de", "del", "con", "mas", "menos", "todavia", "aun", "no", "sabe", "hay", "un", "una", "hora", "sera",
    };

    public static string Money(int amount) => "$" + amount.ToString("N", Pesos);

    // "carne asada, pescado frito o pollo guisado"
    public static string Or(IReadOnlyList<string> items) =>
        items.Count > 1 ? $"{string.Join(", ", items.Take(items.Count - 1))} o {items[^1]}" : string.Concat(items);

    // "¿Usted es una persona?", "¿Hablo con un robot?"
    public static bool AsksIfAPersonAnswers(string message) => WhoAnswers().IsMatch(message);

    [GeneratedRegex(@"\b(es usted|usted es|eres|es|hablo con|me atiende|esto es)\s+(un |una )?(persona|humano|humana|robot|bot|chatbot|m[aá]quina|autom[aá]tic[oa])\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex WhoAnswers();

    // The fixed greeting already answers it (decision 13): no need to ask the model.
    public static bool IsGreetingOnly(string message)
    {
        string[] words = Words(message);
        return words.Any(GreetingWords.Contains) && words.All(word => GreetingWords.Contains(word) || GreetingNeutralWords.Contains(word));
    }

    // "Cancele la sopa", "no cancele" or a question is not: the model has to read those.
    public static bool IsPlainCancel(string message)
    {
        string[] words = Words(NothingWanted().Replace(message, " "));
        return !message.Contains('?', StringComparison.Ordinal)
            && words.Any(CancelWords.Contains)
            && words.All(word => CancelWords.Contains(word) || CancelNeutralWords.Contains(word));
    }

    [GeneratedRegex(@"\bya no quiero (nada|el pedido)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NothingWanted();

    // "¿Cómo va mi pedido?", "¿Ya salió?", "Buenas, ¿cuánto falta?". A message that also asks for something else is not.
    public static bool AsksOrderStatus(string message)
    {
        string[] words = Words(message);
        return words.Any(StatusWords.Contains)
            && words.All(word => StatusWords.Contains(word) || StatusNeutralWords.Contains(word) || GreetingWords.Contains(word) || GreetingNeutralWords.Contains(word));
    }

    // With numbers only those count, because "Cra 12" can be saved as "Carrera 12"; without them, every word does.
    public static bool IsSaid(string value, string said)
    {
        string[] numbers = [.. Numbers().Matches(value).Select(match => match.Value)];
        if (numbers.Length == 0)
        {
            string[] words = Words(said);
            return Words(value).All(word => words.Any(other => IsSimilar(word, other)));
        }

        HashSet<string> saidNumbers = [.. Numbers().Matches(said).Select(match => match.Value)];
        return numbers.All(saidNumbers.Contains);
    }

    [GeneratedRegex("[0-9]+", RegexOptions.CultureInvariant)]
    private static partial Regex Numbers();

    // Lowercase, without accents or plural endings.
    public static string[] Words(string text)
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

    // Allows the typos of a chat in long words. With two typos, "cuanto" would be "cuatro".
    public static bool IsSimilar(string a, string b) =>
        a == b || Math.Min(a.Length, b.Length) switch
        {
            >= 8 => Distance(a, b) <= 2,
            >= 6 => Distance(a, b) <= 1,
            _ => false,
        };

    // Spanish adds "es" after a consonant that can end a word (pasteles, arroces) and "s" after a vowel (postres).
    private static string Singular(string word) =>
        word.Length > 4 && word.EndsWith("ces", StringComparison.Ordinal) && IsVowel(word[^4]) ? word[..^3] + "z"
        : word.Length > 4 && word.EndsWith("es", StringComparison.Ordinal) && "lnrdjsy".Contains(word[^3], StringComparison.Ordinal) && IsVowel(word[^4]) ? word[..^2]
        : word.Length > 3 && word.EndsWith('s') ? word[..^1]
        : word;

    private static bool IsVowel(char c) => "aeiou".Contains(c, StringComparison.Ordinal);

    private static int Distance(string a, string b)
    {
        int[] previous = [.. Enumerable.Range(0, b.Length + 1)];
        for (int i = 1; i <= a.Length; i++)
        {
            int[] current = new int[b.Length + 1];
            current[0] = i;
            for (int j = 1; j <= b.Length; j++)
            {
                int replaced = previous[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1);
                current[j] = Math.Min(replaced, Math.Min(previous[j], current[j - 1]) + 1);
            }

            previous = current;
        }

        return previous[b.Length];
    }
}
