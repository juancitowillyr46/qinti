using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Integration.Tests;

[Collection(DatabaseTests.Name)]
public sealed class OrderTests(DatabaseFixture db)
{
    private const string Sofia = "+573000000101";
    private const string Marta = "+573000000102";

    // PLAN.md hito 5: in cash the order goes to the kitchen with the number of the day at once, and by transfer when the
    // receipt arrives (decision 13). A plain "sí" to the summary gets its buttons again, without the model. A second tap
    // or a second image changes nothing, and the code tells the status. The worker answers a conversation one message at
    // a time, so a second tap is answered after the first one either way.
    [Fact]
    public async Task An_order_goes_to_the_kitchen_once_paid_in_cash_or_when_its_receipt_arrives()
    {
        TestBusiness business = await TestBusiness.CreateAsync(db);
        await business.AcceptTransfersAsync(db);
        db.Model.Reset();

        db.Model.Calls(
            ("set_item", new { offer = "Almuerzo del día", option = "pollo guisado", quantity = 1 }),
            ("set_modality", new { modality = "domicilio" }),
            ("set_customer", new { name = "Sofía Castro", address = "Cra 12 #25-14, apto 502" }));
        await SayAsync(business, Sofia, "Un almuerzo con pollo guisado a domicilio, para Sofía Castro en la Cra 12 #25-14, apto 502");
        await SayAsync(business, Sofia, "Sí, así está bien");
        Assert.Equal(
            ["pay:nequi", "pay:bancolombia", "pay:cash"],
            (await db.Api.MessagesWhenAnsweredAsync(business.ChannelId, Sofia))[^1].GetProperty("buttons").EnumerateArray().Select(b => b.GetProperty("id").GetString()));
        await TapAsync(business, Sofia, "pay:cash", "Efectivo al recibir");
        await TapAsync(business, Sofia, "pay:cash", "Efectivo al recibir");
        string[] sofia = await SayAsync(business, Sofia, "¿Cómo va mi pedido?");

        db.Model.Calls(
            ("set_item", new { offer = "Churrasco", quantity = 1 }),
            ("set_modality", new { modality = "recoger" }),
            ("set_customer", new { name = "Marta Gómez" }));
        await SayAsync(business, Marta, "Un churrasco para recoger, a nombre de Marta Gómez");
        await TapAsync(business, Marta, "pay:nequi", "Nequi");
        await SendReceiptAsync(business, Marta);
        string[] marta = await SendReceiptAsync(business, Marta);

        Assert.Equal(
            [
                "IN Un almuerzo con pollo guisado a domicilio, para Sofía Castro en la Cra 12 #25-14, apto 502",
                $"OUT {business.Greeting}",
                "OUT Gracias, Sofía. Este es su pedido:\n"
                    + "1 x Almuerzo del día con pollo guisado: $14.000\n"
                    + "Domicilio: $3.000\n"
                    + "Total: *$17.000*\n"
                    + "Entrega: Sofía Castro, Cra 12 #25-14, apto 502\n"
                    + "¿Cómo desea pagar?",
                "IN Sí, así está bien",
                "OUT Para confirmar su pedido, elija cómo desea pagar.",
                "IN Efectivo al recibir",
                "OUT Listo. Su pedido #1 ya está en preparación; lo paga en efectivo al recibirlo. Le avisamos cuando salga.",
                "IN Efectivo al recibir",
                "OUT Su pedido #1 está en preparación; le avisamos cuando salga.",
                "IN ¿Cómo va mi pedido?",
                "OUT Su pedido #1 está en preparación; le avisamos cuando salga.",
            ],
            sofia);
        Assert.Equal(
            [
                "IN Un churrasco para recoger, a nombre de Marta Gómez",
                $"OUT {business.Greeting}",
                "OUT Gracias, Marta. Este es su pedido:\n"
                    + "1 x Churrasco: $28.000\n"
                    + "Total: *$28.000*\n"
                    + "Recoge: Marta Gómez, en el local\n"
                    + "¿Cómo desea pagar?",
                "IN Nequi",
                "OUT Puede enviar $28.000 al Nequi 300 000 0000, a nombre de Negocio de prueba. Cuando lo haga, por favor envíenos la captura.",
                "IN IMAGE",
                "OUT Recibimos su comprobante, gracias. Su pedido #2 ya está en preparación; le avisamos cuando esté listo para recoger.",
                "IN IMAGE",
                "OUT Su pedido #2 está en preparación; le avisamos cuando esté listo para recoger.",
            ],
            marta);
        Assert.Equal(0, db.Model.Remaining);
        await AssertTheOrdersWereSavedOnceAsync(business);
    }

    private Task<string[]> SayAsync(TestBusiness business, string phone, string text) =>
        ChatAfterAsync(db.Api.SendAsync(business.ChannelId, phone, text), business, phone);

    private Task<string[]> TapAsync(TestBusiness business, string phone, string buttonId, string title) =>
        ChatAfterAsync(db.Api.TapAsync(business.ChannelId, phone, buttonId, title), business, phone);

    private Task<string[]> SendReceiptAsync(TestBusiness business, string phone) =>
        ChatAfterAsync(db.Api.SendImageAsync(business.ChannelId, phone, TestBusiness.Receipt), business, phone);

    private async Task<string[]> ChatAfterAsync(Task<JsonElement> sending, TestBusiness business, string phone)
    {
        await sending;
        return await db.Api.ChatWhenAnsweredAsync(business.ChannelId, phone);
    }

    private async Task AssertTheOrdersWereSavedOnceAsync(TestBusiness business)
    {
        await using AppDbContext context = db.CreatePostgresContext(business.TenantId);
        DateOnly today = ServiceDay.Of(DateTimeOffset.UtcNow, "America/Bogota");
        var orders = await context.Orders.Where(o => o.ServiceDate == today).OrderBy(o => o.Number)
            .Select(o => new
            {
                o.Number,
                o.Status,
                o.PaymentMethod,
                o.CustomerName,
                o.Address,
                o.Subtotal,
                o.DeliveryFee,
                o.Total,
                Paid = o.PaidAt != null,
                Items = o.Items.Select(i => $"{i.Quantity} x {i.OfferName}, {i.OptionName}: {i.UnitPrice} + {i.ExtraPrice} = {i.LineTotal}").ToList(),
                History = o.History.OrderBy(h => h.ChangedAt).Select(h => h.Status).ToList(),
                Receipt = o.Receipt == null ? null : new { o.Receipt.MimeType, o.Receipt.SizeBytes, o.Receipt.Content },
            })
            .ToListAsync();

        Assert.Equal(
            [
                "#1 InPreparation Cash Sofía Castro, Cra 12 #25-14, apto 502: 14000 + 3000 = 17000, paid False | "
                    + "1 x Almuerzo del día, Pollo guisado: 14000 + 0 = 14000 | InPreparation",
                "#2 InPreparation Nequi Marta Gómez, : 28000 + 0 = 28000, paid True | 1 x Churrasco, Churrasco: 28000 + 0 = 28000 | PendingPayment, InPreparation",
            ],
            orders.Select(o => $"#{o.Number} {o.Status} {o.PaymentMethod} {o.CustomerName}, {o.Address}: {o.Subtotal} + {o.DeliveryFee} = {o.Total}, "
                + $"paid {o.Paid} | {string.Join("; ", o.Items)} | {string.Join(", ", o.History)}"));
        Assert.Null(orders[0].Receipt);
        var receipt = orders[1].Receipt!;
        Assert.Equal((InboundImage.Png, TestBusiness.Receipt.Length), (receipt.MimeType, receipt.SizeBytes));
        Assert.Equal(TestBusiness.Receipt, receipt.Content);
        Assert.Equal(2, await context.OrderCounters.Where(c => c.ServiceDate == today).Select(c => c.LastNumber).SingleAsync());
        Assert.Equal(
            ["Churrasco 1", "Pollo guisado 1"],
            await context.MenuOfferOptions.Where(o => o.SoldCount > 0).OrderBy(o => o.Dish.Name).Select(o => o.Dish.Name + " " + o.SoldCount).ToListAsync());
        Assert.False(await context.Messages.AnyAsync(m => m.Media != null));
        foreach (string? draft in await context.Conversations.Where(c => c.Phone == Sofia || c.Phone == Marta).Select(c => c.Draft).ToListAsync())
        {
            JsonElement saved = JsonSerializer.Deserialize<JsonElement>(draft!);
            Assert.Equal(0, saved.GetProperty("items").GetArrayLength());
            Assert.False(saved.TryGetProperty("shownSummary", out _));
        }
    }
}
