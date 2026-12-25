using Qinti.Api.Domain;

namespace Qinti.UnitTests;

public sealed class OrderTransitionsTests
{
    private const OrderModality Delivery = OrderModality.Delivery;
    private const OrderModality Pickup = OrderModality.Pickup;

    public static TheoryData<OrderStatus, OrderStatus, OrderModality, bool> Transitions => new()
    {
        { OrderStatus.PendingPayment, OrderStatus.InPreparation, Delivery, true },
        { OrderStatus.PendingPayment, OrderStatus.Cancelled, Pickup, true },
        { OrderStatus.PendingPayment, OrderStatus.Expired, Delivery, true },
        { OrderStatus.InPreparation, OrderStatus.Ready, Pickup, true },
        { OrderStatus.InPreparation, OrderStatus.Cancelled, Delivery, true },
        { OrderStatus.Ready, OrderStatus.OutForDelivery, Delivery, true },
        { OrderStatus.Ready, OrderStatus.Delivered, Pickup, true },
        { OrderStatus.Ready, OrderStatus.Cancelled, Delivery, true },
        { OrderStatus.OutForDelivery, OrderStatus.Delivered, Delivery, true },
        { OrderStatus.PendingPayment, OrderStatus.Ready, Pickup, false },
        { OrderStatus.InPreparation, OrderStatus.InPreparation, Delivery, false },
        { OrderStatus.InPreparation, OrderStatus.PendingPayment, Pickup, false },
        { OrderStatus.InPreparation, OrderStatus.Delivered, Pickup, false },
        { OrderStatus.InPreparation, OrderStatus.Expired, Delivery, false },
        { OrderStatus.Ready, OrderStatus.OutForDelivery, Pickup, false },
        { OrderStatus.Ready, OrderStatus.Delivered, Delivery, false },
        { OrderStatus.OutForDelivery, OrderStatus.Cancelled, Delivery, false },
        { OrderStatus.Delivered, OrderStatus.Cancelled, Pickup, false },
        { OrderStatus.Cancelled, OrderStatus.InPreparation, Delivery, false },
        { OrderStatus.Expired, OrderStatus.InPreparation, Pickup, false },
    };

    // docs/testing.md 2: a second tap, a receipt that arrives late or a skipped step must not move an order.
    [Theory]
    [MemberData(nameof(Transitions))]
    public void Only_the_transitions_of_the_order_flow_are_allowed(OrderStatus from, OrderStatus to, OrderModality modality, bool allowed) =>
        Assert.Equal(allowed, OrderTransitions.IsAllowed(from, to, modality));
}
