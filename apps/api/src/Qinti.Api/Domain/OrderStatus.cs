namespace Qinti.Api.Domain;

public enum OrderStatus { PendingPayment, InPreparation, Ready, OutForDelivery, Delivered, Cancelled, Expired }

// The order flow of docs/data-model.md 4: no step is skipped or repeated. Once confirmed, an order is cancelled only by
// the owner, until it leaves with the courier (decision 17).
public static class OrderTransitions
{
    public static bool IsAllowed(OrderStatus from, OrderStatus to, OrderModality modality) => (from, to) switch
    {
        (OrderStatus.PendingPayment, OrderStatus.InPreparation or OrderStatus.Cancelled or OrderStatus.Expired) => true,
        (OrderStatus.InPreparation, OrderStatus.Ready or OrderStatus.Cancelled) => true,
        (OrderStatus.Ready, OrderStatus.Cancelled) => true,
        (OrderStatus.Ready, OrderStatus.OutForDelivery) => modality == OrderModality.Delivery,
        (OrderStatus.Ready, OrderStatus.Delivered) => modality == OrderModality.Pickup,
        (OrderStatus.OutForDelivery, OrderStatus.Delivered) => true,
        _ => false,
    };
}
