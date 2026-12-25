using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Api.Agent;

// What the code tells the team about an order, with the texts of the demo (demo/chat/scenarios.js): the comanda, the
// courier's card and the answers to their buttons. The model never writes to a member.
internal static class MemberReplies
{
    public const string ButtonsOnly = "Por ahora solo puedo atender los botones de cada pedido.";
    public const string AskAboutAnOrder = "Por ahora le puedo decir cómo va un pedido de hoy. Escriba, por ejemplo: ¿Cómo va el 17?";

    // As text with [Listo] for now; the PDF for the thermal printer comes later (decision 18).
    public static string Ticket(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        string header = order.Modality == OrderModality.Delivery
            ? $"*Pedido #{order.Number}, domicilio.* Páselo a la cocina."
            : $"*Pedido #{order.Number}, para recoger: {order.CustomerName}.* Páselo a la cocina.";
        string payment = order.PaymentMethod switch
        {
            PaymentKind.Cash when order.Modality == OrderModality.Delivery => $"Cobrar en efectivo al entregar: {Spanish.Money(order.Total)}",
            PaymentKind.Cash => $"Cobrar al recoger: {Spanish.Money(order.Total)}",
            _ => $"Pagado por {PaymentButtons.NameOf(order.PaymentMethod)}, con comprobante: {Spanish.Money(order.Total)}",
        };
        return string.Join('\n', [header, .. Lines(order), payment]);
    }

    // Only what delivering needs (docs/courier-flow.md 2), and whether to collect, without doubt (docs/courier-flow.md 3).
    public static string ToDeliver(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        string payment = order.PaymentMethod == PaymentKind.Cash
            ? $"Cobrar en efectivo: *{Spanish.Money(order.Total)}*"
            : $"Pagado por {PaymentButtons.NameOf(order.PaymentMethod)}. *No cobrar.*";
        return string.Join('\n', [$"*Pedido #{order.Number} para entregar*", $"{order.CustomerName}, {order.Address}", .. Lines(order), payment]);
    }

    public static string PassedToCourier(Order order, Courier courier)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(courier);
        return $"Listo. Le pasé el pedido #{order.Number} a {courier.Name}{(courier.OrdersToDeliver == 0 ? ", que estaba disponible" : "")}.";
    }

    public static string NoCourier(Order order) =>
        $"Listo. El pedido #{order.Number} quedó listo, pero no hay un domiciliario activo que lo lleve.";

    public static string ReadyForPickup(Order order) =>
        $"Listo. Le avisé a {Spanish.FirstName(order.CustomerName)} que su pedido #{order.Number} está listo para recoger. "
        + "Cuando se lo entregue, toque el botón.";

    public static string OnTheWay(Order order) =>
        $"Listo. Le avisé a {Spanish.FirstName(order.CustomerName)} que su pedido va en camino. Cuando lo entregue, toque el botón.";

    // The courier is thanked by name; the cashier's number can be the counter's, shared by whoever is there.
    public static string Delivered(Order order, TeamMember member)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(member);
        string thanks = order.CourierMemberId == member.Id ? $"Gracias, {member.Name}." : "Gracias.";
        return order.PaymentMethod == PaymentKind.Cash
            ? $"{thanks} Pedido #{order.Number} entregado y cobrado: {Spanish.Money(order.Total)} en efectivo."
            : $"{thanks} Pedido #{order.Number} entregado.";
    }

    // A tap that came late, or twice: the order does not change twice (docs/security.md 5).
    public static string AlreadyMoved(Order order) => $"El pedido #{order.Number} ya {OrderReplies.Progress(order.Status)}.";

    public static string NoOrderNumbered(int number) => $"Hoy no hay un pedido #{number}.";

    // "¿Cómo va el 17?": the owner reads it; nothing changes (docs/architecture.md 5, steps 17 and 18).
    public static string Status(OrderProgress order, Business business)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(business);
        string customer = Spanish.FirstName(order.CustomerName);
        string of = $"El pedido #{order.Number} de {customer}";
        string courier = order.Courier ?? "el domiciliario";
        bool pickup = order.Modality == OrderModality.Pickup;
        string payment = PaymentOf(order, courier);
        string? deliveredAt = order.DeliveredAt is { } at ? business.TimeOfDay(at) : null;
        return order.Status switch
        {
            OrderStatus.PendingPayment => $"{of} espera el pago: {Spanish.Money(order.Total)} por {PaymentButtons.NameOf(order.Payment)}.",
            OrderStatus.InPreparation => $"{of} está en preparación. {payment}",
            OrderStatus.Ready when pickup => $"{of} está listo para recoger. {payment}",
            OrderStatus.Ready => order.Courier is null ? $"{of} está listo, sin domiciliario. {payment}" : $"{of} está listo; lo lleva {courier}. {payment}",
            OrderStatus.OutForDelivery => $"{of} va en camino con {courier}. {payment}",
            OrderStatus.Delivered when pickup && order.Payment == PaymentKind.Cash =>
                $"{customer} recogió el pedido #{order.Number} a las {deliveredAt} y lo pagó en la caja: {Spanish.Money(order.Total)} en efectivo.",
            OrderStatus.Delivered when pickup => $"{customer} recogió el pedido #{order.Number} a las {deliveredAt}. {payment}",
            OrderStatus.Delivered => $"{of} se entregó a las {deliveredAt}. {payment}",
            OrderStatus.Cancelled => $"{of} fue cancelado.",
            OrderStatus.Expired => $"{of} venció sin el pago.",
            _ => throw new ArgumentOutOfRangeException(nameof(order), order.Status, null),
        };
    }

    // The owner never reads that a payment was checked: Qinti only takes the receipt (decision 13).
    private static string PaymentOf(OrderProgress order, string courier) => order.Payment switch
    {
        PaymentKind.Cash when order.Modality == OrderModality.Pickup => $"Se cobra en el local: {Spanish.Money(order.Total)}.",
        PaymentKind.Cash when order.Status == OrderStatus.Delivered => $"{courier} cobró {Spanish.Money(order.Total)} en efectivo.",
        PaymentKind.Cash => $"Se cobra en efectivo al entregar: {Spanish.Money(order.Total)}.",
        _ => $"Pago: {PaymentButtons.NameOf(order.Payment)}, comprobante recibido.",
    };

    private static IEnumerable<string> Lines(Order order) =>
        order.Items
            .Select(item => (Name: MenuChoice.NameOf(item.OfferName, item.OptionName), Item: item))
            .OrderBy(line => line.Name, StringComparer.Ordinal)
            .Select(line => PricedLine.Describe(line.Item.Quantity, line.Name, line.Item.Notes));
}
