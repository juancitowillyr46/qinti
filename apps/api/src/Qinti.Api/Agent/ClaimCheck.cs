using System.Globalization;
using System.Text.RegularExpressions;

namespace Qinti.Api.Agent;

// Replies that tell the customer something was done when no function did it, as in the POC. While the order is being
// put together nothing confirms or cancels it and nothing is in preparation, so saying it is always false.
internal static partial class ClaimCheck
{
    public static bool IsFalse(string reply, bool orderChanged, IEnumerable<int> knownAmounts)
    {
        ArgumentNullException.ThrowIfNull(reply);
        HashSet<int> known = [.. knownAmounts];
        return (!orderChanged && Changed().IsMatch(reply))
            || Confirmed().IsMatch(reply)
            || Cancelled().IsMatch(reply)
            || Progress().IsMatch(reply)
            || Amounts(reply).Any(amount => !known.Contains(amount));
    }

    public static IEnumerable<int> Amounts(string text) =>
        Amount().Matches(text)
            .Select(match => int.TryParse(string.Concat(match.Value.Where(char.IsAsciiDigit)), NumberStyles.None, CultureInfo.InvariantCulture, out int amount) ? amount : -1);

    // "$14.000", "14,000" or "14000": prices have four digits or more. Longer runs, or groups after a space, are phones.
    [GeneratedRegex(@"(?<![\d.,]|\d )(\d{1,3}([.,]\d{3})+|\d{4,6})(?![\d])", RegexOptions.CultureInvariant)]
    private static partial Regex Amount();

    [GeneratedRegex(@"(?<!\bno )\b(anoté|agregué|añadí|actualicé|cambié|quité|guardé|registré|ya tengo (su|tu|sus|tus)|voy a (anotar|agregar|añadir|cambiar|quitar|guardar|registrar)|(he|ha|han|hemos|tengo|ha sido|está|quedó|queda) (anotado|agregado|añadido|actualizado|cambiado|modificado|quitado|guardado|registrado))\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Changed();

    [GeneratedRegex(@"(?<!\bno )\b(confirmé|(he|has|hemos|está|quedó|queda|ha sido) confirmado|pedido confirmado|(?<!\b(así|luego|después|entonces) )confirmamos (tu|su|el) pedido|(vamos a|estamos) prepar(ar|ando)|(se ha|ha sido|fue|quedó|queda) realizado|pedido realizado)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Confirmed();

    [GeneratedRegex(@"(?<!\bno )\b(cancelé|anulé|(he|hemos|está|quedó|queda|ha sido) (cancelado|anulado)|pedido (cancelado|anulado))\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Cancelled();

    [GeneratedRegex(@"\b(en camino|en preparación)\b|(?<!¿)\b(está|están|estará|estarán) list[oa]s?\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Progress();
}
