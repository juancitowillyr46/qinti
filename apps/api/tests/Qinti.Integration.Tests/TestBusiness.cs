using Qinti.Api.Infrastructure.Database;

namespace Qinti.Integration.Tests;

// Each test creates its own business with new ids (docs/testing.md 5), saved through EF like the API saves.
// It has rows in every table of a business, so the isolation tests reach them all, and a greeting of its own,
// so a reply from another business shows. Its WhatsApp channel's external id is that channel's id, like a test channel's.
public sealed record TestBusiness(Guid TenantId, Guid ChannelId, Guid WhatsAppChannelId, string Greeting)
{
    public const string Cashier = "+573000000011";

    public static async Task<TestBusiness> CreateAsync(DatabaseFixture db, string cashierPhone = Cashier)
    {
        ArgumentNullException.ThrowIfNull(db);
        var tenantId = Guid.CreateVersion7();
        string name = $"Negocio {tenantId.ToString("N")[^8..]}";
        var tenant = new Tenant
        {
            Id = tenantId,
            Name = name,
            Timezone = "America/Bogota",
            GreetingText = $"Gracias por comunicarse con {name}. Cuéntenos por favor en qué podemos servirle.",
            DeliveryFee = 3000,
        };
        var cashier = new TenantMember { Phone = cashierPhone, DisplayName = "Luisa" };
        cashier.Roles.Add(new TenantMemberRole { Role = MemberRole.Cashier });
        var channelId = Guid.CreateVersion7();
        var whatsAppChannelId = Guid.CreateVersion7();
        var customer = new Customer { Phone = "+573000000199", Name = "Cliente de prueba" };
        var conversation = new Conversation
        {
            ChannelId = channelId,
            Phone = customer.Phone,
            CustomerId = customer.Id,
            LastInboundAt = DateTimeOffset.UtcNow,
            LastActivityAt = DateTimeOffset.UtcNow,
        };

        await using AppDbContext context = db.CreatePostgresContext(tenant.Id);
        context.Tenants.Add(tenant);
        context.TenantMembers.Add(cashier);
        context.Channels.AddRange(
            new Channel { Id = channelId, Kind = ChannelKind.Simulator, ExternalId = channelId.ToString(), DisplayPhone = "+573000000001" },
            new Channel { Id = whatsAppChannelId, Kind = ChannelKind.Whatsapp, ExternalId = whatsAppChannelId.ToString(), DisplayPhone = "+573000000002" });
        context.PaymentMethods.Add(new PaymentMethod { Kind = PaymentKind.Cash, IsEnabled = true, SortOrder = 1 });
        context.Customers.Add(customer);
        context.Conversations.Add(conversation);
        context.Messages.Add(new Message
        {
            ConversationId = conversation.Id,
            Direction = MessageDirection.In,
            Kind = MessageKind.Text,
            Body = "Hola",
            ExternalId = $"test-{Guid.NewGuid():N}",
            Status = MessageStatus.Processed,
            Attempts = 1,
            CreatedAt = DateTimeOffset.UtcNow,
        });
        await context.SaveChangesAsync();
        return new TestBusiness(tenantId, channelId, whatsAppChannelId, tenant.GreetingText);
    }
}
