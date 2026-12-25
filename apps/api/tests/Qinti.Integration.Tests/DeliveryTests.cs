using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Integration.Tests;

[Collection(DatabaseTests.Name)]
public sealed class DeliveryTests(DatabaseFixture db)
{
    private const string Sofia = "+573000000101";
    private const string Marta = "+573000000102";
    private const string Bogota = "America/Bogota";

    // docs/testing.md 3, the backbone: Sofía orders, the cashier gets the comanda and taps Listo, the courier leaves and
    // delivers, and the order ends DELIVERED with $17.000. It goes through the queue, the business, the roles, the
    // buttons, the statuses and the recipients, and each person taps the buttons Qinti sent them. The owner's question
    // changes nothing.
    [Fact]
    public async Task A_delivery_goes_from_the_cashier_to_the_courier_and_ends_delivered_with_17000()
    {
        TestBusiness business = await TestBusiness.CreateAsync(db);
        db.Model.Reset();

        db.Model.Calls(
            ("set_item", new { offer = "Almuerzo del día", option = "pollo guisado", quantity = 1 }),
            ("set_modality", new { modality = "domicilio" }),
            ("set_customer", new { name = "Sofía Castro", address = "Cra 12 #25-14, apto 502" }));
        await SayAsync(business, Sofia, "Un almuerzo con pollo guisado a domicilio, para Sofía Castro en la Cra 12 #25-14, apto 502");
        await TapAsync(business, Sofia, "Efectivo al recibir");
        await TapAsync(business, TestBusiness.Cashier, "Listo");
        await TapAsync(business, TestBusiness.Courier, "Salí con el pedido");
        await TapAsync(business, TestBusiness.Courier, "Entregado y cobrado");
        await SayAsync(business, TestBusiness.Owner, "¿Cómo va el 1?");

        await using AppDbContext context = db.CreatePostgresContext(business.TenantId);
        SavedOrder order = await TodaysOrderAsync(context);
        Assert.Equal(
            "#1 Delivered Cash 17000, paid on delivery True, courier Pedro | InPreparation Agent, Ready Member Luisa, "
                + "OutForDelivery Member Pedro, Delivered Member Pedro",
            order.ToString());
        Assert.Equal(
            [
                "IN Un almuerzo con pollo guisado a domicilio, para Sofía Castro en la Cra 12 #25-14, apto 502",
                $"OUT {business.Greeting}",
                "OUT Gracias, Sofía. Este es su pedido:\n"
                    + "1 x Almuerzo del día con pollo guisado: $14.000\n"
                    + "Domicilio: $3.000\n"
                    + "Total: *$17.000*\n"
                    + "Entrega: Sofía Castro, Cra 12 #25-14, apto 502\n"
                    + "¿Cómo desea pagar? [Efectivo al recibir]",
                "IN Efectivo al recibir",
                "OUT Listo. Su pedido #1 ya está en preparación; lo paga en efectivo al recibirlo. Le avisamos cuando salga.",
                "OUT Su pedido #1 va en camino. Tenga listos $17.000 en efectivo, por favor.",
                "OUT Su pedido #1 fue entregado; recibimos $17.000 en efectivo. ¡Gracias por su compra y buen provecho!",
            ],
            await ChatAsync(business, Sofia));
        Assert.Equal(
            [
                "OUT *Pedido #1, domicilio.* Páselo a la cocina.\n"
                    + "1 x Almuerzo del día con pollo guisado\n"
                    + "Cobrar en efectivo al entregar: $17.000 [Listo]",
                "IN Listo",
                "OUT Listo. Le pasé el pedido #1 a Pedro, que estaba disponible.",
            ],
            await ChatAsync(business, TestBusiness.Cashier));
        Assert.Equal(
            [
                "OUT *Pedido #1 para entregar*\n"
                    + "Sofía Castro, Cra 12 #25-14, apto 502\n"
                    + "1 x Almuerzo del día con pollo guisado\n"
                    + "Cobrar en efectivo: *$17.000* [Salí con el pedido]",
                "IN Salí con el pedido",
                "OUT Listo. Le avisé a Sofía que su pedido va en camino. Cuando lo entregue, toque el botón. [Entregado y cobrado]",
                "IN Entregado y cobrado",
                "OUT Gracias, Pedro. Pedido #1 entregado y cobrado: $17.000 en efectivo.",
            ],
            await ChatAsync(business, TestBusiness.Courier));
        Assert.Equal(
            ["IN ¿Cómo va el 1?", $"OUT El pedido #1 de Sofía se entregó a las {order.DeliveredAtInBogota}. Pedro cobró $17.000 en efectivo."],
            await ChatAsync(business, TestBusiness.Owner));
        Assert.Equal(
            [(Sofia, 3), (TestBusiness.Cashier, 2), (TestBusiness.Courier, 3), (TestBusiness.Owner, 1)],
            await MessagesAboutAsync(context, order.Id, Sofia, TestBusiness.Cashier, TestBusiness.Courier, TestBusiness.Owner));
        Assert.Equal(0, db.Model.Remaining);
    }

    // docs/testing.md 3 and docs/security.md 5: the customer taps the id of the cashier's Listo and nothing happens, nor
    // from the courier's number or from the cashier of another business, whose owner cannot read the order either. The
    // cashier taps it twice and the order changes once. A pickup paid by transfer, which the cashier hands over.
    [Fact]
    public async Task Every_button_is_checked_again_for_role_business_and_status()
    {
        TestBusiness business = await TestBusiness.CreateAsync(db);
        TestBusiness another = await TestBusiness.CreateAsync(db);
        await business.AcceptTransfersAsync(db);
        db.Model.Reset();

        db.Model.Calls(
            ("set_item", new { offer = "Churrasco", quantity = 1 }),
            ("set_modality", new { modality = "recoger" }),
            ("set_customer", new { name = "Marta Gómez" }));
        await SayAsync(business, Marta, "Un churrasco para recoger, a nombre de Marta Gómez");
        await TapAsync(business, Marta, "Nequi");
        await SendReceiptAsync(business, Marta);
        string ready = await ButtonIdAsync(business, TestBusiness.Cashier, "Listo");
        await TapIdAsync(business, Marta, ready);
        await TapIdAsync(business, TestBusiness.Courier, ready);
        await TapIdAsync(another, TestBusiness.Cashier, ready);
        await SayAsync(another, TestBusiness.Owner, "¿Cómo va el 1?");
        await TapIdAsync(business, TestBusiness.Cashier, ready);
        await TapIdAsync(business, TestBusiness.Cashier, ready);
        await TapAsync(business, TestBusiness.Cashier, "Entregado");

        Assert.Equal(
            [
                "IN Un churrasco para recoger, a nombre de Marta Gómez",
                $"OUT {business.Greeting}",
                "OUT Gracias, Marta. Este es su pedido:\n"
                    + "1 x Churrasco: $28.000\n"
                    + "Total: *$28.000*\n"
                    + "Recoge: Marta Gómez, en el local\n"
                    + "¿Cómo desea pagar? [Nequi] [Bancolombia] [Efectivo al recoger]",
                "IN Nequi",
                "OUT Puede enviar $28.000 al Nequi 300 000 0000, a nombre de Negocio de prueba. Cuando lo haga, por favor envíenos la captura.",
                "IN IMAGE",
                "OUT Recibimos su comprobante, gracias. Su pedido #1 ya está en preparación; le avisamos cuando esté listo para recoger.",
                "IN Listo",
                "OUT Su pedido #1 está listo. Puede pasar a recogerlo cuando quiera.",
                "OUT Su pedido #1 fue entregado. ¡Gracias por su compra y buen provecho!",
            ],
            await ChatAsync(business, Marta));
        Assert.Equal(
            [
                "OUT *Pedido #1, para recoger: Marta Gómez.* Páselo a la cocina.\n"
                    + "1 x Churrasco\n"
                    + "Pagado por Nequi, con comprobante: $28.000 [Listo]",
                "IN Listo",
                "OUT Listo. Le avisé a Marta que su pedido #1 está listo para recoger. Cuando se lo entregue, toque el botón. [Entregado]",
                "IN Listo",
                "OUT El pedido #1 ya está listo.",
                "IN Entregado",
                "OUT Gracias. Pedido #1 entregado.",
            ],
            await ChatAsync(business, TestBusiness.Cashier));
        Assert.Equal(["IN Listo"], await ChatAsync(business, TestBusiness.Courier));
        Assert.Equal(["IN Listo"], await ChatAsync(another, TestBusiness.Cashier));
        Assert.Equal(["IN ¿Cómo va el 1?", "OUT Hoy no hay un pedido #1."], await ChatAsync(another, TestBusiness.Owner));

        await using AppDbContext context = db.CreatePostgresContext(business.TenantId);
        Assert.Equal(
            "#1 Delivered Nequi 28000, paid on delivery False, courier - | PendingPayment Agent, InPreparation Agent, Ready Member Luisa, "
                + "Delivered Member Luisa",
            (await TodaysOrderAsync(context)).ToString());
        await using AppDbContext asAnother = db.CreatePostgresContext(another.TenantId);
        Assert.False(await asAnother.Orders.AnyAsync(o => o.ServiceDate == Today));
        Assert.Equal(0, db.Model.Remaining);
    }

    private static DateOnly Today => ServiceDay.Of(DateTimeOffset.UtcNow, Bogota);

    private async Task SayAsync(TestBusiness business, string phone, string text)
    {
        await db.Api.SendAsync(business.ChannelId, phone, text);
        await db.Api.MessagesWhenAnsweredAsync(business.ChannelId, phone);
    }

    // As a person does it: the button with that title in the latest message of the chat that brought it.
    private async Task TapAsync(TestBusiness business, string phone, string title) =>
        await TapIdAsync(business, phone, await ButtonIdAsync(business, phone, title), title);

    private async Task TapIdAsync(TestBusiness business, string phone, string buttonId, string title = "Listo")
    {
        await db.Api.TapAsync(business.ChannelId, phone, buttonId, title);
        await db.Api.MessagesWhenAnsweredAsync(business.ChannelId, phone);
    }

    private async Task SendReceiptAsync(TestBusiness business, string phone)
    {
        await db.Api.SendImageAsync(business.ChannelId, phone, TestBusiness.Receipt);
        await db.Api.MessagesWhenAnsweredAsync(business.ChannelId, phone);
    }

    private async Task<string> ButtonIdAsync(TestBusiness business, string phone, string title)
    {
        string? id = (await db.Api.MessagesWhenAnsweredAsync(business.ChannelId, phone))
            .Reverse()
            .Where(m => m.GetProperty("buttons").ValueKind == JsonValueKind.Array)
            .SelectMany(m => m.GetProperty("buttons").EnumerateArray())
            .Where(b => b.GetProperty("title").GetString() == title)
            .Select(b => b.GetProperty("id").GetString())
            .FirstOrDefault();
        Assert.True(id is not null, $"Qinti did not send {phone} a button [{title}].");
        return id;
    }

    // "IN text" and "OUT text", with the titles of the buttons Qinti sent.
    private async Task<string[]> ChatAsync(TestBusiness business, string phone) =>
    [
        .. (await db.Api.MessagesWhenAnsweredAsync(business.ChannelId, phone)).Select(m =>
        {
            string text = m.GetProperty("text").GetString() ?? m.GetProperty("kind").GetString()!;
            string buttons = m.GetProperty("buttons") is { ValueKind: JsonValueKind.Array } sent
                ? " " + string.Join(' ', sent.EnumerateArray().Select(b => $"[{b.GetProperty("title").GetString()}]"))
                : "";
            return $"{m.GetProperty("direction").GetString()} {text}{buttons}";
        }),
    ];

    private static async Task<SavedOrder> TodaysOrderAsync(AppDbContext context) =>
        await context.Orders.Where(o => o.ServiceDate == Today)
            .Select(o => new SavedOrder(
                o.Id,
                $"#{o.Number} {o.Status} {o.PaymentMethod} {o.Total}",
                o.PaidAt != null && o.PaidAt == o.DeliveredAt,
                context.TenantMembers.Where(m => m.Id == o.CourierMemberId).Select(m => m.DisplayName).FirstOrDefault(),
                o.DeliveredAt,
                o.History.OrderBy(h => h.ChangedAt)
                    .Select(h => $"{h.Status} {h.Source}{context.TenantMembers.Where(m => m.Id == h.MemberId).Select(m => " " + m.DisplayName).FirstOrDefault()}")
                    .ToList()))
            .SingleAsync();

    // messages.order_id: what Qinti sent each number about the order (docs/data-model.md 3).
    private static async Task<(string Phone, int Messages)[]> MessagesAboutAsync(AppDbContext context, Guid orderId, params string[] phones)
    {
        Dictionary<string, int> about = await context.Messages
            .Where(m => m.OrderId == orderId && m.Direction == MessageDirection.Out)
            .GroupBy(m => context.Conversations.Where(c => c.Id == m.ConversationId).Select(c => c.Phone).First())
            .ToDictionaryAsync(group => group.Key, group => group.Count());
        return [.. phones.Select(phone => (phone, about.GetValueOrDefault(phone)))];
    }

    private sealed record SavedOrder(Guid Id, string Summary, bool PaidOnDelivery, string? Courier, DateTimeOffset? DeliveredAt, List<string> History)
    {
        public string DeliveredAtInBogota =>
            TimeZoneInfo.ConvertTime(DeliveredAt!.Value, TimeZoneInfo.FindSystemTimeZoneById(Bogota)).ToString("HH:mm", CultureInfo.InvariantCulture);

        public override string ToString() =>
            $"{Summary}, paid on delivery {PaidOnDelivery}, courier {Courier ?? "-"} | {string.Join(", ", History)}";
    }
}
