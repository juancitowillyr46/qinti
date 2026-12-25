using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Qinti.Api.Infrastructure.Database;

public sealed class UpperSnakeEnumConverter<T>()
    : ValueConverter<T, string>(value => ToCode(value), code => FromCode(code))
    where T : struct, Enum
{
    private static readonly Dictionary<T, string> CodeByValue =
        Enum.GetValues<T>().ToDictionary(value => value, value => UpperSnake.ToCode(value.ToString()));

    private static readonly Dictionary<string, T> ValueByCode =
        CodeByValue.ToDictionary(pair => pair.Value, pair => pair.Key, StringComparer.Ordinal);

    private static string ToCode(T value) =>
        CodeByValue.TryGetValue(value, out string? code)
            ? code
            : throw new InvalidOperationException($"'{value}' is not a value of {typeof(T).Name}.");

    private static T FromCode(string code) =>
        ValueByCode.TryGetValue(code, out T value)
            ? value
            : throw new InvalidOperationException($"'{code}' is not a code of {typeof(T).Name}.");
}
