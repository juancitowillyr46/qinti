using System.Text.RegularExpressions;

namespace Qinti.Api.Domain;

public static partial class PhoneNumber
{
    // E.164, as the database checks it: a plus sign and 7 to 15 digits, the first one not zero.
    public const string E164Pattern = @"^\+[1-9][0-9]{6,14}$";

    private const string ColombiaCode = "57";
    private const int ColombianNumberLength = 10;
    private const string InternationalPrefix = "00";

    /// <summary>The number as people type it, turned into E.164, or null if it is not a phone number.</summary>
    public static string? Normalize(string? typed)
    {
        string compact = Separators().Replace(typed ?? string.Empty, string.Empty);
        string candidate = compact switch
        {
            ['+', ..] => compact,
            _ when compact.StartsWith(InternationalPrefix, StringComparison.Ordinal) => "+" + compact[InternationalPrefix.Length..],
            _ when compact.Length == ColombianNumberLength => "+" + ColombiaCode + compact,
            _ when IsColombianWithCode(compact) => "+" + compact,
            _ => string.Empty,
        };
        return E164().IsMatch(candidate) ? candidate : null;
    }

    private static bool IsColombianWithCode(string digits) =>
        digits.Length == ColombiaCode.Length + ColombianNumberLength && digits.StartsWith(ColombiaCode, StringComparison.Ordinal);

    [GeneratedRegex(E164Pattern)]
    private static partial Regex E164();

    [GeneratedRegex(@"[\s\-.()]")]
    private static partial Regex Separators();
}
