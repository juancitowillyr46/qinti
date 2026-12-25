namespace Qinti.Api.Infrastructure.Database;

internal static class Check
{
    public static string InList<TEnum>(string column)
        where TEnum : struct, Enum =>
        $"{column} in ({string.Join(", ", UpperSnake.GetCodes(typeof(TEnum)).Select(code => $"'{code}'"))})";

    public static string E164(string column) => $"{column} ~ '^\\+[1-9][0-9]{{6,14}}$'";
}
