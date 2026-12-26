using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Integration.Tests;

[Collection(DatabaseTests.Name)]
public sealed class WhatsAppTests(DatabaseFixture db)
{
    private const string Sofia = "+573000000101";
    private const string Marta = "+573000000102";

    // docs/testing.md 3: only what Meta signed reaches the queue, and only for a channel Qinti knows by its phone number id
    // and its WABA (docs/security.md 3, steps 2 to 4); the rest is answered 200, so Meta does not send it again. The
    // answer goes back through WhatsApp, from the business's number and with its channel's token.
    [Fact]
    public async Task The_webhook_saves_only_signed_messages_of_a_known_channel()
    {
        TestBusiness business = await TestBusiness.CreateAsync(db);

        using HttpResponseMessage forged = await db.Api.PostToWebhookAsync(MetaWebhook.Text(business, Sofia, "Buenas tardes"), secret: "another-secret");
        using HttpResponseMessage unknownNumber = await db.Api.PostToWebhookAsync(MetaWebhook.Text("100000000000999", business.WabaId, Sofia, "Hola"));
        using HttpResponseMessage anotherWaba = await db.Api.PostToWebhookAsync(MetaWebhook.Text(business.WhatsAppPhoneNumberId, "200000000000999", Sofia, "Hola"));
        using HttpResponseMessage signed = await db.Api.PostToWebhookAsync(MetaWebhook.Text(business, Sofia, "Buenas tardes"));

        Assert.Equal(HttpStatusCode.Unauthorized, forged.StatusCode);
        Assert.Equal("INVALID_SIGNATURE", (await forged.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK], [unknownNumber.StatusCode, anotherWaba.StatusCode, signed.StatusCode]);
        Assert.Equal(["IN Buenas tardes", $"OUT {business.Greeting}"], await db.WhatsAppChatWhenAnsweredAsync(business, Sofia));
        SentMessage greeting = Assert.Single(await db.WhatsApp.SentToAsync(business, Sofia, count: 1));
        Assert.Equal((business.Greeting, ApiFactory.WhatsAppAccessToken), (greeting.Line, greeting.Token));
    }

    // docs/architecture.md 7: each message goes out through the channel where its number last wrote to the business.
    // Marta orders from WhatsApp; the cashier, who wrote once from the simulator, gets the comanda there, and her Listo
    // reaches Marta on WhatsApp. Nothing for the cashier goes to WhatsApp, and Marta has no chat on the simulator.
    [Fact]
    public async Task Each_reply_goes_out_through_the_channel_where_its_number_last_wrote()
    {
        TestBusiness business = await TestBusiness.CreateAsync(db);
        db.Model.Reset();

        await db.Api.SendAsync(business.ChannelId, TestBusiness.Cashier, "Hola");
        await db.Api.MessagesWhenAnsweredAsync(business.ChannelId, TestBusiness.Cashier);
        db.Model.Calls(
            ("set_item", new { offer = "Churrasco", quantity = 1 }),
            ("set_modality", new { modality = "recoger" }),
            ("set_customer", new { name = "Marta Gómez" }));
        await PostAsync(MetaWebhook.Text(business, Marta, "Un churrasco para recoger, a nombre de Marta Gómez"));
        SentMessage summary = (await db.WhatsApp.SentToAsync(business, Marta, count: 2))[^1];
        await PostAsync(MetaWebhook.ButtonReply(business, Marta, summary.ButtonId("Efectivo al recoger"), "Efectivo al recoger"));
        await db.WhatsApp.SentToAsync(business, Marta, count: 3);
        string ready = await db.Api.ButtonIdAsync(business.ChannelId, TestBusiness.Cashier, "Listo");
        await db.Api.TapAsync(business.ChannelId, TestBusiness.Cashier, ready, "Listo");

        Assert.Equal(
            [
                business.Greeting,
                "Gracias, Marta. Este es su pedido:\n"
                    + "1 x Churrasco: $28.000\n"
                    + "Total: *$28.000*\n"
                    + "Recoge: Marta Gómez, en el local\n"
                    + "¿Cómo desea pagar? [Efectivo al recoger]",
                "Listo. Su pedido #1 ya está en preparación; lo paga al recogerlo. Le avisamos cuando esté listo.",
                "Su pedido #1 está listo. Puede pasar a recogerlo; lo paga en el local: $28.000.",
            ],
            (await db.WhatsApp.SentToAsync(business, Marta, count: 4)).Select(m => m.Line));
        Assert.Equal(
            [
                "IN Hola",
                "OUT Por ahora solo puedo atender los botones de cada pedido.",
                "OUT *Pedido #1, para recoger: Marta Gómez.* Páselo a la cocina.\n"
                    + "1 x Churrasco\n"
                    + "Cobrar al recoger: $28.000 [Listo]",
                "IN Listo",
                "OUT Listo. Le avisé a Marta que su pedido #1 está listo para recoger. Cuando se lo entregue, toque el botón. [Entregado y cobrado]",
            ],
            await db.Api.ChatWhenAnsweredAsync(business.ChannelId, TestBusiness.Cashier, withButtons: true));
        Assert.Empty(await db.WhatsApp.SentToAsync(business, TestBusiness.Cashier, count: 0));
        Assert.Empty(await db.Api.ChatWhenAnsweredAsync(business.ChannelId, Marta));
        Assert.Equal(0, db.Model.Remaining);
    }

    // docs/testing.md 3: a send that fails on the way (a dropped connection, Meta's 5xx or 429) is tried again until it
    // arrives; one that Meta refuses for what it says (any other 4xx) is not tried again and stays FAILED (founder,
    // 2026-12-26: both of his WhatsApp tests lost the summary to a dropped connection).
    [Fact]
    public async Task A_send_that_fails_on_the_way_is_tried_again_and_one_Meta_refuses_is_not()
    {
        TestBusiness business = await TestBusiness.CreateAsync(db);
        db.WhatsApp.FailNext(business, Sofia, null, HttpStatusCode.ServiceUnavailable);
        db.WhatsApp.FailNext(business, Marta, HttpStatusCode.BadRequest);

        await PostAsync(MetaWebhook.Text(business, Sofia, "Buenas tardes"));
        await PostAsync(MetaWebhook.Text(business, Marta, "Buenas tardes"));

        SentMessage greeting = Assert.Single(await db.WhatsApp.SentToAsync(business, Sofia, count: 1));
        Assert.Equal(business.Greeting, greeting.Line);
        await db.WhatsAppReplyReachesAsync(business, Sofia, MessageStatus.Sent);
        await db.WhatsAppReplyReachesAsync(business, Marta, MessageStatus.Failed);
        Assert.Equal((3, 1), (db.WhatsApp.AttemptsTo(business, Sofia), db.WhatsApp.AttemptsTo(business, Marta)));
        Assert.Empty(await db.WhatsApp.SentToAsync(business, Marta, count: 0));
    }

    private async Task PostAsync(string notification)
    {
        using HttpResponseMessage response = await db.Api.PostToWebhookAsync(notification);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
