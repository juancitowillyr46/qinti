using Qinti.Api.Domain;

namespace Qinti.Api.Infrastructure.Database;

internal static class Check
{
    public static string InList<TEnum>(string column)
        where TEnum : struct, Enum =>
        $"{column} in ({string.Join(", ", UpperSnake.GetCodes(typeof(TEnum)).Select(code => $"'{code}'"))})";

    public static string E164(string column) => $"{column} ~ '{PhoneNumber.E164Pattern}'";

    public static string Is<TEnum>(string column, TEnum value)
        where TEnum : struct, Enum =>
        $"{column} = '{UpperSnake.ToCode(value.ToString())}'";
}
