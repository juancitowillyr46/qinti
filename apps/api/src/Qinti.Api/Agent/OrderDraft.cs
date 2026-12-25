using System.Text.Json;
using System.Text.Json.Serialization;
using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Http;

namespace Qinti.Api.Agent;

internal sealed record DraftItem(Guid OptionId, int Quantity, string? Notes);

// conversations.draft: the order lives on the server until the customer accepts the summary (docs/architecture.md 6).
internal sealed record OrderDraft
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(new UpperSnakeNamingPolicy()) },
    };

    public IReadOnlyList<DraftItem> Items { get; init; } = [];

    public OrderModality? Modality { get; init; }

    public string? Name { get; init; }

    public string? Address { get; init; }

    // The last summary the customer saw: only that one can be paid (PLAN.md hito 5).
    public string? ShownSummary { get; init; }

    public static OrderDraft Read(string? json) => json is null ? new OrderDraft() : JsonSerializer.Deserialize<OrderDraft>(json, Json) ?? new OrderDraft();

    public string ToJson() => JsonSerializer.Serialize(this, Json);

    public int QuantityOf(Guid optionId) => Items.FirstOrDefault(item => item.OptionId == optionId)?.Quantity ?? 0;

    // The final quantity of an option; zero takes it out. Without new notes, the line keeps the ones it had.
    public OrderDraft WithItem(Guid optionId, int quantity, string? notes)
    {
        DraftItem? current = Items.FirstOrDefault(item => item.OptionId == optionId);
        if (quantity == 0)
        {
            return this with { Items = [.. Items.Where(item => item != current)] };
        }

        var changed = new DraftItem(optionId, quantity, notes ?? current?.Notes);
        return this with { Items = current is null ? [.. Items, changed] : [.. Items.Select(item => item == current ? changed : item)] };
    }

    // The customer's data stays for the next order.
    public OrderDraft WithoutOrder() => this with { Items = [], ShownSummary = null };

    // A draft from another day, or with a dish that ran out, keeps only what can still be sold.
    public OrderDraft OnMenu(MenuCatalog menu) => this with { Items = [.. Items.Where(item => menu.FindOption(item.OptionId) is not null)] };

    // What the customer still has to give, in Spanish, as the model reads it. The phone number is not asked: WhatsApp gives it.
    public IReadOnlyList<string> Missing()
    {
        (bool IsMissing, string Field)[] fields =
        [
            (Items.Count == 0, "platos"),
            (Modality is null, "si es a domicilio o para recoger"),
            (Name is null, "nombre"),
            (Modality == OrderModality.Delivery && Address is null, "dirección"),
        ];
        return [.. fields.Where(field => field.IsMissing).Select(field => field.Field)];
    }
}
