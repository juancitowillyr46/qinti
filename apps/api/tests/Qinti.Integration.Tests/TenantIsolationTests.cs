using Microsoft.EntityFrameworkCore;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Integration.Tests;

// The isolation test of docs/testing.md 3, at the database level: each barrier, alone, keeps business A out of B.
// With both barriers on, a test can't tell if one of them is broken. Hito 3 adds the version with messages.
[Collection(DatabaseTests.Name)]
public sealed class TenantIsolationTests(DatabaseFixture db)
{
    private static readonly string[] TablesOfABusiness = ["tenant_members", "member_roles", "channels", "payment_methods"];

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

        Assert.Equal(a.TenantId, await ResolveChannelAsync(beforeKnowingTheBusiness, "SIMULATOR", a.ChannelId));
        Assert.Null(await ResolveChannelAsync(beforeKnowingTheBusiness, "WHATSAPP", a.ChannelId));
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
            asA.PaymentMethods.Add(new PaymentMethod { TenantId = b.TenantId, Kind = PaymentKind.Nequi, IsEnabled = true, SortOrder = 2 });
            await asA.SaveChangesAsync();
            Assert.Equal([PaymentKind.Cash, PaymentKind.Nequi], await asA.PaymentMethods.OrderBy(p => p.SortOrder).Select(p => p.Kind).ToListAsync());
        }

        await using AppDbContext asB = db.CreatePostgresContext(b.TenantId);
        await using AppDbContext withoutBusiness = db.CreatePostgresContext(tenantId: null);
        Assert.Equal([PaymentKind.Cash], await asB.PaymentMethods.Select(p => p.Kind).ToListAsync());
        Assert.Empty(await VisibleToEfAsync(withoutBusiness));
    }

    private static Task<List<Guid>> VisibleToPostgresAsync(AppDbContext context, string table, string businessColumn)
    {
        string sql = $"select distinct {businessColumn} as \"Value\" from public.{table}";
        return context.Database.SqlQueryRaw<Guid>(sql).ToListAsync();
    }

    private static Task<Guid?> ResolveChannelAsync(AppDbContext context, string kind, Guid channelId) =>
        context.Database
            .SqlQuery<Guid?>($"select tenant_id as \"Value\" from public.resolve_channel({kind}, {channelId.ToString()})")
            .SingleOrDefaultAsync();

    private static async Task<List<Guid>> VisibleToEfAsync(AppDbContext context) =>
    [
        .. (await context.Tenants.Select(t => t.Id).ToListAsync())
            .Concat(await context.TenantMembers.Select(m => m.TenantId).ToListAsync())
            .Concat(await context.Set<TenantMemberRole>().Select(r => r.TenantId).ToListAsync())
            .Concat(await context.Channels.Select(c => c.TenantId).ToListAsync())
            .Concat(await context.PaymentMethods.Select(p => p.TenantId).ToListAsync())
            .Distinct(),
    ];
}
