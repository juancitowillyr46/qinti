using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Api.Agent;

internal sealed record PricedLine(MenuChoice Choice, DraftItem Item)
{
    public OrderLine ToOrderLine() => new(Choice.Price, Choice.ExtraPrice, Item.Quantity);

    public string Describe() => $"{Item.Quantity} x {Choice.Name}{(Item.Notes is null ? "" : $" ({Item.Notes})")}";
}

// The draft with today's prices. The summary, its total and its buttons are written here, never by the model (decision 6).
internal sealed class PricedDraft
{
    private const string SummaryTitle = "Este es su pedido:";

    private readonly int _deliveryFee;

    public PricedDraft(OrderDraft draft, MenuCatalog menu, int deliveryFee)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentNullException.ThrowIfNull(menu);
        Draft = draft;
        _deliveryFee = deliveryFee;
        Lines = [.. draft.Items.Select(item => menu.FindOption(item.OptionId) is { } choice ? new PricedLine(choice, item) : null).OfType<PricedLine>()];
        Totals = OrderPricing.Totals(Lines.Select(line => line.ToOrderLine()), draft.Modality ?? OrderModality.Pickup, deliveryFee);
    }

    public OrderDraft Draft { get; }

    public IReadOnlyList<PricedLine> Lines { get; }

    public OrderTotals Totals { get; }

    public bool IsComplete => Draft.Missing().Count == 0;

    public bool HasNewSummary => Summary() is { } summary && summary != Draft.ShownSummary;

    // The model must not see the summaries: it copies them with prices of its own (docs/architecture.md 6).
    public static bool IsSummary(string text) => text.Contains(SummaryTitle, StringComparison.Ordinal);

    public IEnumerable<int> Amounts() =>
        [.. Lines.Select(line => line.ToOrderLine().Total), Totals.Subtotal, _deliveryFee, Totals.Total];

    public string State()
    {
        List<string> state = [Lines.Count == 0 ? "Pedido vacío." : $"Pedido: {string.Join("; ", Lines.Select(line => line.Describe()))}."];
        if (Draft.Modality is { } modality)
        {
            state.Add(modality == OrderModality.Delivery ? "A domicilio." : "Para recoger en el local.");
        }

        IReadOnlyList<string> missing = Draft.Missing();
        state.Add(missing.Count > 0
            ? $"Falta: {string.Join(", ", missing)}."
            : "Pedido completo: el cliente ya vio el resumen con el total y los botones para pagar. Si cambia algo, usa la función.");
        return string.Join(' ', state);
    }

    public string? Summary()
    {
        if (!IsComplete)
        {
            return null;
        }

        bool delivery = Draft.Modality == OrderModality.Delivery;
        return string.Join('\n',
        [
            $"Gracias, {FirstName(Draft.Name!)}. {SummaryTitle}",
            .. Lines.Select(line => $"{line.Describe()}: {Spanish.Money(line.ToOrderLine().Total)}"),
            .. (delivery ? [$"Domicilio: {Spanish.Money(Totals.DeliveryFee)}"] : Array.Empty<string>()),
            $"Total: *{Spanish.Money(Totals.Total)}*",
            delivery ? $"Entrega: {Draft.Name}, {Draft.Address}" : $"Recoge: {Draft.Name}, en el local",
            "¿Cómo desea pagar?",
        ]);
    }

    // The business's payment methods in its order, as reply buttons: WhatsApp allows three, one per method (decision 13).
    public IReadOnlyList<OutboundButton>? PaymentButtons(IEnumerable<PaymentKind> methods) =>
        methods.Select(kind => kind switch
        {
            PaymentKind.Nequi => new OutboundButton("pay:nequi", "Nequi"),
            PaymentKind.Bancolombia => new OutboundButton("pay:bancolombia", "Bancolombia"),
            PaymentKind.Cash => new OutboundButton("pay:cash", Draft.Modality == OrderModality.Pickup ? "Efectivo al recoger" : "Efectivo al recibir"),
            _ => throw new ArgumentOutOfRangeException(nameof(methods), kind, null),
        }).ToList() is { Count: > 0 } buttons ? buttons : null;

    private static string FirstName(string name) => name.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
}
