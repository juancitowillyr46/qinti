using System.Diagnostics.CodeAnalysis;
using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Api.Agent;

// What the code tells a customer about an order, with the texts of the demo (demo/chat/scenarios.js). The model never
// confirms, cancels or tells the status of an order (decision 6).
internal static class OrderReplies
{
    public const string NoMenuToday = "Hoy todavía no tenemos el menú del día. Por favor escríbanos un poco más tarde.";
    public const string ClosedForToday = "Por hoy ya no recibimos más pedidos. Gracias por escribirnos.";
    public const string Cancelled = "Listo, cancelé su pedido. Si desea pedir algo más, aquí estamos.";
    public const string NoOrder = "No tiene un pedido en curso. Si desea pedir algo, cuéntenos.";
    public const string CannotSeeImages = "Por ahora no puedo ver imágenes. ¿Me cuenta por escrito qué necesita?";
    public const string ChooseHowToPay = "Para confirmar su pedido, elija cómo desea pagar.";

    private const string SendTheReceipt = "Cuando lo haga, por favor envíenos la captura.";

    // Nothing is sold without a published menu or after its closing time (decision 15a).
    public static bool IsClosed([NotNullWhen(false)] TodaysMenu? menu, DateTimeOffset now, [NotNullWhen(true)] out string? reply)
    {
        reply = menu is null ? NoMenuToday
            : now > menu.OrdersUntil || menu.Offers.Count == 0 ? ClosedForToday
            : null;
        return reply is not null;
    }

    public static string Missing(IReadOnlyList<string> missing) => $"Para confirmar su pedido falta: {string.Join(", ", missing)}.";

    public static string Placed(Order order, PaymentMethod method) => method.Kind switch
    {
        PaymentKind.Cash when order.Modality == OrderModality.Delivery =>
            $"Listo. Su pedido #{order.Number} ya está en preparación; lo paga en efectivo al recibirlo. Le avisamos cuando salga.",
        PaymentKind.Cash => $"Listo. Su pedido #{order.Number} ya está en preparación; lo paga al recogerlo. Le avisamos cuando esté listo.",
        PaymentKind.Nequi => $"Puede enviar {Spanish.Money(order.Total)} al Nequi {method.AccountNumber}, a nombre de {method.HolderName}. {SendTheReceipt}",
        PaymentKind.Bancolombia =>
            $"Puede transferir {Spanish.Money(order.Total)} a la {AccountName(method.AccountType!.Value)} Bancolombia {method.AccountNumber}, "
            + $"a nombre de {method.HolderName}. {SendTheReceipt}",
        _ => throw new ArgumentOutOfRangeException(nameof(method), method.Kind, null),
    };

    public static string ReceiptTaken(Order order) =>
        $"Recibimos su comprobante, gracias. Su pedido #{order.Number} ya está en preparación; {WhenWeTellYou(order.Modality)}.";

    // One line per order of the day, or nothing when there is none.
    public static string? Status(IReadOnlyList<TodaysOrder> orders) =>
        orders.Count == 0 ? null : string.Join('\n', orders.Select(order => $"Su pedido #{order.Number} {Progress(order.Status)}{WhatComesNext(order)}"));

    public static string CannotCancel(TodaysOrder order) =>
        $"Su pedido #{order.Number} ya {Progress(order.Status)}, así que por este chat no puedo cancelarlo.";

    // The cashier's Listo, for a pickup: in cash, it is paid at the counter (decision 13).
    public static string ReadyForPickup(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        return order.PaymentMethod == PaymentKind.Cash
            ? $"Su pedido #{order.Number} está listo. Puede pasar a recogerlo; lo paga en el local: {Spanish.Money(order.Total)}."
            : $"Su pedido #{order.Number} está listo. Puede pasar a recogerlo cuando quiera.";
    }

    // The courier's "Salí con el pedido" (decision 13).
    public static string OnTheWay(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        return order.PaymentMethod == PaymentKind.Cash
            ? $"Su pedido #{order.Number} va en camino. Tenga listos {Spanish.Money(order.Total)} en efectivo, por favor."
            : $"Su pedido #{order.Number} va en camino.";
    }

    // "Entregado y cobrado", or "Entregado" when it was paid by transfer.
    public static string Delivered(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        string delivered = order.PaymentMethod == PaymentKind.Cash
            ? $"Su pedido #{order.Number} fue entregado; recibimos {Spanish.Money(order.Total)} en efectivo."
            : $"Su pedido #{order.Number} fue entregado.";
        return $"{delivered} ¡Gracias por su compra y buen provecho!";
    }

    public static string Progress(OrderStatus status) => status switch
    {
        OrderStatus.PendingPayment => "está pendiente del pago",
        OrderStatus.InPreparation => "está en preparación",
        OrderStatus.Ready => "está listo",
        OrderStatus.OutForDelivery => "va en camino",
        OrderStatus.Delivered => "fue entregado",
        OrderStatus.Cancelled => "fue cancelado",
        OrderStatus.Expired => "venció sin el pago",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
    };

    private static string WhatComesNext(TodaysOrder order) => order.Status switch
    {
        OrderStatus.PendingPayment => ". Cuando haga la transferencia, por favor envíenos la captura.",
        OrderStatus.InPreparation => $"; {WhenWeTellYou(order.Modality)}.",
        OrderStatus.Ready when order.Modality == OrderModality.Pickup => ". Puede pasar a recogerlo cuando quiera.",
        OrderStatus.Ready => "; le avisamos cuando salga.",
        _ => ".",
    };

    private static string WhenWeTellYou(OrderModality modality) =>
        modality == OrderModality.Delivery ? "le avisamos cuando salga" : "le avisamos cuando esté listo para recoger";

    private static string AccountName(AccountType type) => type == AccountType.Savings ? "cuenta de ahorros" : "cuenta corriente";
}
