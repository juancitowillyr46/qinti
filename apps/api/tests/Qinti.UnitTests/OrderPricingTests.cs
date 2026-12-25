using Qinti.Api.Domain;

namespace Qinti.UnitTests;

public sealed class OrderPricingTests
{
    private const int DeliveryFee = 3000;

    public static TheoryData<OrderLine[], OrderModality, int> Orders => new()
    {
        { [new OrderLine(Price: 14000, ExtraPrice: 0, Quantity: 1)], OrderModality.Delivery, 17000 },
        { [new OrderLine(Price: 14000, ExtraPrice: 2000, Quantity: 2), new OrderLine(Price: 28000, ExtraPrice: 0, Quantity: 1)], OrderModality.Delivery, 63000 },
        { [new OrderLine(Price: 14000, ExtraPrice: 0, Quantity: 1)], OrderModality.Pickup, 14000 },
    };

    // (price + extra) x quantity, plus the delivery fee only when it is delivered (docs/testing.md 2).
    [Theory]
    [MemberData(nameof(Orders))]
    public void The_total_is_price_plus_extra_times_quantity_plus_the_delivery_fee(OrderLine[] lines, OrderModality modality, int total) =>
        Assert.Equal(total, OrderPricing.Totals(lines, modality, DeliveryFee).Total);
}
