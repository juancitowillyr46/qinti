using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Api.Agent;

internal sealed record PricedLine(MenuChoice Choice, DraftItem Item)
{
    public OrderLine ToOrderLine() => new(Choice.Price, Choice.ExtraPrice, Item.Quantity);

    public string Describe() => Describe(Item.Quantity, Choice.Name, Item.Notes);

    // As the summary and the comanda say it: "1 x Almuerzo del día con pollo guisado (sin cebolla)".
    public static string Describe(int quantity, string name, string? notes) => $"{quantity} x {name}{(notes is null ? "" : $" ({notes})")}";

    public OrderItem ToOrderItem() => new()
    {
        OptionId = Item.OptionId,
        OfferName = Choice.Offer.Name,
        OptionName = Choice.Option.DishName,
        UnitPrice = Choice.Price,
        ExtraPrice = Choice.ExtraPrice,
        Quantity = Item.Quantity,
        Notes = Item.Notes,
    };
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
            $"Gracias, {Spanish.FirstName(Draft.Name!)}. {SummaryTitle}",
            .. Lines.Select(line => $"{line.Describe()}: {Spanish.Money(line.ToOrderLine().Total)}"),
            .. (delivery ? [$"Domicilio: {Spanish.Money(Totals.DeliveryFee)}"] : Array.Empty<string>()),
            $"Total: *{Spanish.Money(Totals.Total)}*",
            delivery ? $"Entrega: {Draft.Name}, {Draft.Address}" : $"Recoge: {Draft.Name}, en el local",
            "¿Cómo desea pagar?",
        ]);
    }

    public OutboundMessage SummaryMessage(string to, IEnumerable<PaymentKind> methods, DateTimeOffset at) =>
        new(Guid.CreateVersion7(), to, Summary()!, PaymentButtons.For(methods, Draft.Modality!.Value), List: null, at);

    // The summary the customer paid, with today's prices; the address only goes with a delivery.
    public Order ToOrder(int number, DateOnly serviceDate, Conversation conversation, PaymentKind payment)
    {
        ArgumentNullException.ThrowIfNull(conversation);
        OrderModality modality = Draft.Modality!.Value;
        var order = new Order
        {
            Number = number,
            ServiceDate = serviceDate,
            CustomerId = conversation.CustomerId!.Value,
            ConversationId = conversation.Id,
            Modality = modality,
            CustomerName = Draft.Name!,
            Address = modality == OrderModality.Delivery ? Draft.Address : null,
            PaymentMethod = payment,
            Subtotal = Totals.Subtotal,
            DeliveryFee = Totals.DeliveryFee,
            Total = Totals.Total,
        };
        foreach (PricedLine line in Lines)
        {
            order.Items.Add(line.ToOrderItem());
        }

        return order;
    }
}
