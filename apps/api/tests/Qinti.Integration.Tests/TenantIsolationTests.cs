using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Integration.Tests;

// The isolation test of docs/testing.md 3. At the database level each barrier, alone, keeps business A out of B: with both
// on, a test can't tell if one of them is broken. Through the API both are on, as in production.
[Collection(DatabaseTests.Name)]
public sealed class TenantIsolationTests(DatabaseFixture db)
{
    private static readonly string[] TablesOfABusiness =
    [
        "tenant_members", "member_roles", "channels", "payment_methods", "customers", "conversations", "messages",
        "dishes", "daily_menus", "menu_offers", "menu_offer_options", "tool_calls", "model_calls",
        "orders", "order_items", "order_status_history", "order_counters", "payment_receipts",
    ];

    [Fact]
    public async Task Postgres_alone_shows_the_agent_only_the_business_of_the_message()
    {
        TestBusiness a = await TestBusiness.CreateAsync(db);
        await TestBusiness.CreateAsync(db);

        await using AppDbContext asA = db.CreateAgentContext(a.TenantId);
        await using AppDbContext beforeKnowingTheBusiness = db.CreateAgentContext(tenantId: null);
        Assert.Equal([a.TenantId], await VisibleToPostgresAsync(asA, "tenants", "id"));
        Assert.Empty(await VisibleToPostgresAsync(beforeKnowingTheBusiness, "tenants", "id"));
        foreach (string table in TablesOfABusiness)
        {
            Assert.Equal([a.TenantId], await VisibleToPostgresAsync(asA, table, "tenant_id"));
            Assert.Empty(await VisibleToPostgresAsync(beforeKnowingTheBusiness, table, "tenant_id"));
        }

        Assert.Equal(a.TenantId, await ResolveChannelAsync(beforeKnowingTheBusiness, "SIMULATOR", a.ChannelId.ToString(), wabaId: null));
        Assert.Null(await ResolveChannelAsync(beforeKnowingTheBusiness, "WHATSAPP", a.ChannelId.ToString(), wabaId: null));
        Assert.Equal(a.TenantId, await ResolveChannelAsync(beforeKnowingTheBusiness, "WHATSAPP", a.WhatsAppPhoneNumberId, a.WabaId));
        Assert.Null(await ResolveChannelAsync(beforeKnowingTheBusiness, "WHATSAPP", a.WhatsAppPhoneNumberId, wabaId: null));
        Assert.Null(await ResolveChannelAsync(beforeKnowingTheBusiness, "WHATSAPP", a.WhatsAppPhoneNumberId, "200000000000999"));
    }

    [Fact]
    public async Task Ef_alone_shows_and_saves_only_the_business_of_the_context()
    {
        TestBusiness a = await TestBusiness.CreateAsync(db);
        TestBusiness b = await TestBusiness.CreateAsync(db);

        // The migrations user is not limited by RLS: whatever it sees here comes from EF's Tenant filter.
        await using (AppDbContext asA = db.CreatePostgresContext(a.TenantId))
        {
            Assert.Equal([a.TenantId], await VisibleToEfAsync(asA));
            asA.PaymentMethods.Add(new PaymentMethod
            {
                TenantId = b.TenantId,
                Kind = PaymentKind.Nequi,
                AccountNumber = "300 000 0000",
                HolderName = "Negocio de prueba",
                IsEnabled = true,
                SortOrder = 4,
            });
            await asA.SaveChangesAsync();
            Assert.Equal([PaymentKind.Cash, PaymentKind.Nequi], await asA.PaymentMethods.OrderBy(p => p.SortOrder).Select(p => p.Kind).ToListAsync());
        }

        await using AppDbContext asB = db.CreatePostgresContext(b.TenantId);
        await using AppDbContext withoutBusiness = db.CreatePostgresContext(tenantId: null);
        Assert.Equal([PaymentKind.Cash], await asB.PaymentMethods.Select(p => p.Kind).ToListAsync());
        Assert.Empty(await VisibleToEfAsync(withoutBusiness));
    }

    [Fact]
    public async Task The_same_number_writes_to_two_businesses_and_each_sees_only_its_own()
    {
        const string LuisaAsPeopleTypeIt = "300 000 0011";
        TestBusiness whereLuisaIsTheCashier = await TestBusiness.CreateAsync(db);
        TestBusiness whereLuisaIsACustomer = await TestBusiness.CreateAsync(db, cashierPhone: "+573000000099");

        await db.Api.SendAsync(whereLuisaIsTheCashier.ChannelId, LuisaAsPeopleTypeIt, "Hola, soy Luisa");
        await db.Api.SendAsync(whereLuisaIsACustomer.ChannelId, TestBusiness.Cashier, "Buenas tardes");

        Assert.Equal(
            ["IN Hola, soy Luisa", "OUT Por ahora solo puedo atender los botones de cada pedido."],
            await db.Api.ChatWhenAnsweredAsync(whereLuisaIsTheCashier.ChannelId, TestBusiness.Cashier));
        Assert.Equal(
            ["IN Buenas tardes", $"OUT {whereLuisaIsACustomer.Greeting}"],
            await db.Api.ChatWhenAnsweredAsync(whereLuisaIsACustomer.ChannelId, TestBusiness.Cashier));
    }

    [Fact]
    public async Task From_the_simulator_a_real_channel_answers_404_like_one_that_does_not_exist()
    {
        TestBusiness business = await TestBusiness.CreateAsync(db);

        JsonElement real = await NotFoundAsync(business.WhatsAppChannelId);
        JsonElement missing = await NotFoundAsync(Guid.CreateVersion7());

        Assert.Equal(missing.GetProperty("code").GetString(), real.GetProperty("code").GetString());
        Assert.Equal(missing.GetProperty("detail").GetString(), real.GetProperty("detail").GetString());
    }

    private async Task<JsonElement> NotFoundAsync(Guid channelId)
    {
        using HttpResponseMessage response = await db.Api.PostMessageAsync(channelId, "+573000000101", "Buenas tardes");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static Task<List<Guid>> VisibleToPostgresAsync(AppDbContext context, string table, string businessColumn)
    {
        string sql = $"select distinct {businessColumn} as \"Value\" from public.{table}";
        return context.Database.SqlQueryRaw<Guid>(sql).ToListAsync();
    }

    private static Task<Guid?> ResolveChannelAsync(AppDbContext context, string kind, string externalId, string? wabaId) =>
        context.Database
            .SqlQuery<Guid?>($"select tenant_id as \"Value\" from public.resolve_channel({kind}, {externalId}, {wabaId})")
            .SingleOrDefaultAsync();

    private static async Task<List<Guid>> VisibleToEfAsync(AppDbContext context) =>
    [
        .. (await context.Tenants.Select(t => t.Id).ToListAsync())
            .Concat(await context.TenantMembers.Select(m => m.TenantId).ToListAsync())
            .Concat(await context.Set<TenantMemberRole>().Select(r => r.TenantId).ToListAsync())
            .Concat(await context.Channels.Select(c => c.TenantId).ToListAsync())
            .Concat(await context.PaymentMethods.Select(p => p.TenantId).ToListAsync())
            .Concat(await context.Customers.Select(c => c.TenantId).ToListAsync())
            .Concat(await context.Conversations.Select(c => c.TenantId).ToListAsync())
            .Concat(await context.Messages.Select(m => m.TenantId).ToListAsync())
            .Concat(await context.Dishes.Select(d => d.TenantId).ToListAsync())
            .Concat(await context.DailyMenus.Select(m => m.TenantId).ToListAsync())
            .Concat(await context.MenuOffers.Select(o => o.TenantId).ToListAsync())
            .Concat(await context.MenuOfferOptions.Select(o => o.TenantId).ToListAsync())
            .Concat(await context.ToolCalls.Select(c => c.TenantId).ToListAsync())
            .Concat(await context.ModelCalls.Select(c => c.TenantId).ToListAsync())
            .Concat(await context.Orders.Select(o => o.TenantId).ToListAsync())
            .Concat(await context.OrderItems.Select(i => i.TenantId).ToListAsync())
            .Concat(await context.OrderStatusChanges.Select(h => h.TenantId).ToListAsync())
            .Concat(await context.OrderCounters.Select(c => c.TenantId).ToListAsync())
            .Concat(await context.PaymentReceipts.Select(r => r.TenantId).ToListAsync())
            .Distinct(),
    ];
}
