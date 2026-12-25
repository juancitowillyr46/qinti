using Qinti.Api.Infrastructure.Database;

namespace Qinti.Integration.Tests;

// Each test creates its own business with new ids (docs/testing.md 5), saved through EF like the API saves.
public sealed record TestBusiness(Guid TenantId, Guid ChannelId)
{
    public static async Task<TestBusiness> CreateAsync(DatabaseFixture db)
    {
        ArgumentNullException.ThrowIfNull(db);
        var tenant = new Tenant
        {
            Name = "Negocio de prueba",
            Timezone = "America/Bogota",
            GreetingText = "Gracias por comunicarse con Negocio de prueba. Cuéntenos por favor en qué podemos servirle.",
            DeliveryFee = 3000,
        };
        var cashier = new TenantMember { Phone = "+573000000011", DisplayName = "Luisa" };
        cashier.Roles.Add(new TenantMemberRole { Role = MemberRole.Cashier });
        var channelId = Guid.CreateVersion7();

        await using AppDbContext context = db.CreatePostgresContext(tenant.Id);
        context.Tenants.Add(tenant);
        context.TenantMembers.Add(cashier);
        context.Channels.Add(new Channel { Id = channelId, Kind = ChannelKind.Simulator, ExternalId = channelId.ToString(), DisplayPhone = "+573000000001" });
        context.PaymentMethods.Add(new PaymentMethod { Kind = PaymentKind.Cash, IsEnabled = true, SortOrder = 1 });
        await context.SaveChangesAsync();
        return new TestBusiness(tenant.Id, channelId);
    }
}
