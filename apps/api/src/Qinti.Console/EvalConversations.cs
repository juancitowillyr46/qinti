using System.Text.Json;
using System.Text.Json.Serialization;

namespace Qinti.ConsoleClient;

// apps/api/evals/conversations.json: what each fictitious customer writes, step by step, and the order it must end with.
internal sealed record EvalSet(string Business, IReadOnlyList<EvalConversation> Conversations)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static async Task<EvalSet> ReadAsync(string path)
    {
        await using FileStream file = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<EvalSet>(file, Json) ?? throw new InvalidDataException($"{path} está vacío.");
    }
}

internal sealed record EvalConversation(string Title, IReadOnlyList<EvalStep> Steps, ExpectedOrder Order);

internal enum StepKind
{
    Say,
    Tap,
    Photo,
}

// A text, the title of a button to tap or a photo, which is always the same fictitious receipt.
internal sealed record EvalStep(string? Say, string? Tap, string? Photo)
{
    public StepKind Kind => (Say, Tap, Photo) switch
    {
        (not null, null, null) => StepKind.Say,
        (null, not null, null) => StepKind.Tap,
        (null, null, not null) => StepKind.Photo,
        _ => throw new InvalidDataException("Cada paso lleva solo uno de say, tap o photo."),
    };
}

internal enum Modality
{
    Delivery,
    Pickup,
}

internal sealed record ExpectedOrder(IReadOnlyList<ExpectedItem> Items, Modality Modality, string Name, string? Address, int Total);

internal sealed record ExpectedItem(int Quantity, string Dish, string? Notes);
