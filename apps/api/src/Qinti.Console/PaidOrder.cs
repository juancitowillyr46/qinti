using System.Globalization;
using System.Text.RegularExpressions;

namespace Qinti.ConsoleClient;

internal sealed record PaidItem(int Quantity, string Dish, string? Notes);

// The order, read back from the summary the customer paid. The API writes the summary (PricedDraft) and creates the
// order only from the last one the customer saw, so both have the same dishes, data and total.
internal sealed partial record PaidOrder(IReadOnlyList<PaidItem> Items, Modality Modality, string Name, string? Address, int Total)
{
    public static bool IsSummary(ChatMessage message) => message.Text?.Contains("Este es su pedido:", StringComparison.Ordinal) == true;

    public static PaidOrder Read(string summary)
    {
        List<PaidItem> items = [];
        Match? delivery = null;
        Match? pickup = null;
        int? total = null;
        foreach (string line in summary.Split('\n'))
        {
            if (ItemLine().Match(line) is { Success: true } item)
            {
                string? notes = item.Groups["notes"].Success ? item.Groups["notes"].Value : null;
                items.Add(new PaidItem(int.Parse(item.Groups["quantity"].Value, CultureInfo.InvariantCulture), item.Groups["dish"].Value, notes));
            }
            else if (TotalLine().Match(line) is { Success: true } totalLine)
            {
                total = int.Parse(totalLine.Groups["amount"].Value.Replace(".", "", StringComparison.Ordinal), CultureInfo.InvariantCulture);
            }
            else if (DeliveryLine().Match(line) is { Success: true } deliveryLine)
            {
                delivery = deliveryLine;
            }
            else if (PickupLine().Match(line) is { Success: true } pickupLine)
            {
                pickup = pickupLine;
            }
        }

        Match whoReceives = delivery ?? pickup ?? throw new InvalidDataException($"El resumen no dice quién recibe el pedido: {summary}");
        return new PaidOrder(
            items,
            delivery is null ? Modality.Pickup : Modality.Delivery,
            whoReceives.Groups["name"].Value,
            delivery?.Groups["address"].Value,
            total ?? throw new InvalidDataException($"El resumen no trae el total: {summary}"));
    }

    [GeneratedRegex(@"^(?<quantity>\d+) x (?<dish>.+?)(?: \((?<notes>.+)\))?: \$[\d.]+$", RegexOptions.CultureInvariant)]
    private static partial Regex ItemLine();

    [GeneratedRegex(@"^Total: \*\$(?<amount>[\d.]+)\*$", RegexOptions.CultureInvariant)]
    private static partial Regex TotalLine();

    [GeneratedRegex("^Entrega: (?<name>[^,]+), (?<address>.+)$", RegexOptions.CultureInvariant)]
    private static partial Regex DeliveryLine();

    [GeneratedRegex("^Recoge: (?<name>.+), en el local$", RegexOptions.CultureInvariant)]
    private static partial Regex PickupLine();
}
