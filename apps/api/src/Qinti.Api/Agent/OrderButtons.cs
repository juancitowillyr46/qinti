using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Api.Agent;

// A tapped order button: the status it asks for and the order it names.
internal sealed record OrderTap(OrderStatus Target, Guid OrderId);

// The buttons of the cashier and the courier. Each id names its order, because a cashier can have several comandas
// open; a tap is checked again for role, business and status before anything changes (docs/security.md 5).
internal static class OrderButtons
{
    private static readonly Dictionary<OrderStatus, string> Actions = new()
    {
        [OrderStatus.Ready] = "ready",
        [OrderStatus.OutForDelivery] = "out-for-delivery",
        [OrderStatus.Delivered] = "delivered",
    };

    public static OutboundButton Ready(Order order) => Button(OrderStatus.Ready, order, "Listo");

    public static OutboundButton LeaveForDelivery(Order order) => Button(OrderStatus.OutForDelivery, order, "Salí con el pedido");

    // In cash, handing it over is also collecting it (decision 13).
    public static OutboundButton Deliver(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        return Button(OrderStatus.Delivered, order, order.PaymentMethod == PaymentKind.Cash ? "Entregado y cobrado" : "Entregado");
    }

    public static OrderTap? Tapped(string? buttonId)
    {
        if (buttonId?.Split(':') is not [string action, string id] || !Guid.TryParse(id, out Guid orderId))
        {
            return null;
        }

        OrderStatus[] targets = [.. Actions.Where(a => a.Value == action).Select(a => a.Key)];
        return targets is [OrderStatus target] ? new OrderTap(target, orderId) : null;
    }

    private static OutboundButton Button(OrderStatus target, Order order, string title)
    {
        ArgumentNullException.ThrowIfNull(order);
        return new OutboundButton($"{Actions[target]}:{order.Id}", title);
    }
}
