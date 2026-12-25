namespace Qinti.Api.Domain;

public enum OrderModality { Delivery, Pickup }

public sealed record OrderLine(int Price, int ExtraPrice, int Quantity)
{
    public int Total => (Price + ExtraPrice) * Quantity;
}

public sealed record OrderTotals(int Subtotal, int DeliveryFee)
{
    public int Total => Subtotal + DeliveryFee;
}

// Pesos without cents (docs/data-model.md 1). Decision 6: the totals come from here, never from the model.
public static class OrderPricing
{
    public const int MaxQuantity = 50;

    public static OrderTotals Totals(IEnumerable<OrderLine> lines, OrderModality modality, int deliveryFee) =>
        new(lines.Sum(line => line.Total), modality == OrderModality.Delivery ? deliveryFee : 0);
}
