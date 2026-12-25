using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Api.Agent;

// The summary's payment buttons, one per method of the business and in its order: WhatsApp allows three (decision 13).
// A tap comes back with the id of its button.
internal static class PaymentButtons
{
    public static IReadOnlyList<OutboundButton>? For(IEnumerable<PaymentKind> methods, OrderModality modality) =>
        methods.Select(kind => new OutboundButton(IdOf(kind), TitleOf(kind, modality))).ToList() is { Count: > 0 } buttons ? buttons : null;

    public static PaymentKind? Tapped(string? buttonId) =>
        Enum.GetValues<PaymentKind>().Where(kind => IdOf(kind) == buttonId).Select(kind => (PaymentKind?)kind).SingleOrDefault();

    public static string NameOf(PaymentKind kind) => kind switch
    {
        PaymentKind.Nequi => "Nequi",
        PaymentKind.Bancolombia => "Bancolombia",
        PaymentKind.Cash => "Efectivo",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    private static string IdOf(PaymentKind kind) => $"pay:{kind.ToString().ToLowerInvariant()}";

    private static string TitleOf(PaymentKind kind, OrderModality modality) => kind switch
    {
        PaymentKind.Cash => modality == OrderModality.Pickup ? "Efectivo al recoger" : "Efectivo al recibir",
        _ => NameOf(kind),
    };
}
