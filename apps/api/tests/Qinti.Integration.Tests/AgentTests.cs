using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Integration.Tests;

[Collection(DatabaseTests.Name)]
public sealed class AgentTests(DatabaseFixture db)
{
    private const string Sofia = "+573000000101";

    // docs/testing.md 3: a dish that is not on today's menu, one the customer did not ask for and a made-up price are
    // rejected, and the summary is written by the code with the prices of the database (decision 6).
    [Fact]
    public async Task The_model_cannot_invent_dishes_or_prices()
    {
        TestBusiness business = await TestBusiness.CreateAsync(db);
        await business.AcceptTransfersAsync(db);
        db.Model.Reset();

        await SayAsync(business, "Buenas tardes");
        db.Model
            .Calls(("set_item", new { offer = "lasaña", quantity = 1 }))
            .Says("Hoy no tenemos lasaña. Tenemos almuerzo del día y churrasco.");
        await SayAsync(business, "Quiero una lasaña");
        db.Model
            .Calls(("set_item", new { offer = "Almuerzo del día", option = "carne asada", quantity = 1 }))
            .Calls(("set_item", new { offer = "Almuerzo del día", option = "pollo guisado", quantity = 1 }), ("set_modality", new { modality = "domicilio" }))
            .Says("Le anoté el almuerzo con pollo guisado, son $12.000. ¿A nombre de quién lo enviamos y a qué dirección?")
            .Says("Le anoté el almuerzo con pollo guisado. ¿A nombre de quién lo enviamos y a qué dirección?");
        await SayAsync(business, "Entonces un almuerzo con pollo guisado, a domicilio");
        db.Model.Calls(("set_customer", new { name = "Sofía Castro", address = "Cra 12 #25-14, apto 502" }));
        JsonElement[] chat = await SayAsync(business, "Sofía Castro, Cra 12 #25-14, apto 502");

        Assert.Equal(
            [
                "IN Buenas tardes",
                $"OUT {business.Greeting}",
                "IN Quiero una lasaña",
                "OUT Hoy no tenemos lasaña. Tenemos almuerzo del día y churrasco.",
                "IN Entonces un almuerzo con pollo guisado, a domicilio",
                "OUT Le anoté el almuerzo con pollo guisado. ¿A nombre de quién lo enviamos y a qué dirección?",
                "IN Sofía Castro, Cra 12 #25-14, apto 502",
                "OUT Gracias, Sofía. Este es su pedido:\n"
                    + "1 x Almuerzo del día con pollo guisado: $14.000\n"
                    + "Domicilio: $3.000\n"
                    + "Total: *$17.000*\n"
                    + "Entrega: Sofía Castro, Cra 12 #25-14, apto 502\n"
                    + "¿Cómo desea pagar?",
            ],
            chat.Select(m => $"{m.GetProperty("direction").GetString()} {m.GetProperty("text").GetString()}"));
        Assert.Equal(
            ["pay:nequi Nequi", "pay:bancolombia Bancolombia", "pay:cash Efectivo al recibir"],
            chat[^1].GetProperty("buttons").EnumerateArray().Select(b => $"{b.GetProperty("id").GetString()} {b.GetProperty("title").GetString()}"));
        Assert.Equal(0, db.Model.Remaining);
        await AssertTheCallsWereLoggedAsync(business);
    }

    private async Task<JsonElement[]> SayAsync(TestBusiness business, string text)
    {
        await db.Api.SendAsync(business.ChannelId, Sofia, text);
        return await db.Api.MessagesWhenAnsweredAsync(business.ChannelId, Sofia);
    }

    // model_calls is the usage counter of each business from the first day (docs/data-model.md 3).
    private async Task AssertTheCallsWereLoggedAsync(TestBusiness business)
    {
        await using AppDbContext context = db.CreatePostgresContext(business.TenantId);
        Guid conversationId = await context.Conversations.Where(c => c.Phone == Sofia).Select(c => c.Id).SingleAsync();
        Assert.Equal(7, await context.ModelCalls.CountAsync(c => c.ConversationId == conversationId));
        Assert.Equal(
            ["set_customer OK", "set_item ERROR", "set_item ERROR", "set_item OK", "set_modality OK"],
            (await context.ToolCalls.Where(c => c.ConversationId == conversationId).Select(c => c.ToolName + (c.IsError ? " ERROR" : " OK")).ToListAsync())
                .Order(StringComparer.Ordinal));
    }
}
