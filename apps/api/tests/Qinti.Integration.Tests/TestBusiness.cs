using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Integration.Tests;

// Each test creates its own business with new ids (docs/testing.md 5), saved through EF like the API saves. Its team is
// the demo's: Rosa, the owner and admin; Luisa, the cashier; and Pedro, the courier.
// It has rows in every table of a business, so the isolation tests reach them all, and a greeting of its own,
// so a reply from another business shows. Its WhatsApp channel has Meta's ids of its own: the phone number id is the
// channel's id, and the WABA is the business's. Today's menu is the demo's: the lunch at $14.000 with three secos to
// choose from, and a churrasco. Its only order is from yesterday, paid with a receipt, so today's numbers start at #1.
public sealed record TestBusiness(Guid TenantId, Guid ChannelId, Guid WhatsAppChannelId, string Greeting)
{
    public const string Owner = "+573000000010";
    public const string Cashier = "+573000000011";
    public const string Courier = "+573000000012";

    // The name of the secret with the WhatsApp token, which ApiFactory sets.
    public const string AccessTokenRef = "whatsapp-token-test";

    // A generic receipt, never a real one: a PNG of one pixel.
    public static readonly byte[] Receipt = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNkYAAAAAYAAjCB0C8AAAAASUVORK5CYII=");

    private static readonly TimeSpan Bogota = TimeSpan.FromHours(-5);

    public string WhatsAppPhoneNumberId => WhatsAppChannelId.ToString();

    public string WabaId => WabaOf(TenantId);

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
        var owner = new TenantMember { Phone = Owner, DisplayName = "Rosa" };
        owner.Roles.Add(new TenantMemberRole { Role = MemberRole.Owner });
        owner.Roles.Add(new TenantMemberRole { Role = MemberRole.Admin });
        var cashier = new TenantMember { Phone = cashierPhone, DisplayName = "Luisa" };
        cashier.Roles.Add(new TenantMemberRole { Role = MemberRole.Cashier });
        var courier = new TenantMember { Phone = Courier, DisplayName = "Pedro" };
        courier.Roles.Add(new TenantMemberRole { Role = MemberRole.Courier });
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
        var message = new Message
        {
            ConversationId = conversation.Id,
            Direction = MessageDirection.In,
            Kind = MessageKind.Text,
            Body = "Hola",
            ExternalId = $"test-{Guid.NewGuid():N}",
            Status = MessageStatus.Processed,
            Attempts = 1,
            CreatedAt = DateTimeOffset.UtcNow,
        };

        await using AppDbContext context = db.CreatePostgresContext(tenant.Id);
        context.Tenants.Add(tenant);
        context.TenantMembers.AddRange(owner, cashier, courier);
        context.Channels.AddRange(
            new Channel { Id = channelId, Kind = ChannelKind.Simulator, ExternalId = channelId.ToString(), DisplayPhone = "+573000000001" },
            new Channel
            {
                Id = whatsAppChannelId,
                Kind = ChannelKind.Whatsapp,
                ExternalId = whatsAppChannelId.ToString(),
                WabaId = WabaOf(tenantId),
                DisplayPhone = "+573000000002",
                AccessTokenRef = AccessTokenRef,
            });
        context.PaymentMethods.Add(new PaymentMethod { Kind = PaymentKind.Cash, IsEnabled = true, SortOrder = 3 });
        context.Customers.Add(customer);
        context.Conversations.Add(conversation);
        context.Messages.Add(message);
        context.ToolCalls.Add(new ToolCall
        {
            ConversationId = conversation.Id,
            MessageId = message.Id,
            ToolName = "set_modality",
            Arguments = """{"modality":"recoger"}""",
            Result = "\"Guardado: para recoger.\"",
            DurationMs = 1,
        });
        context.ModelCalls.Add(new ModelCall { ConversationId = conversation.Id, MessageId = message.Id, Model = "scripted", DurationMs = 1 });
        MenuOfferOption churrasco = AddTodaysMenu(context, tenant.Timezone);
        AddYesterdaysOrder(context, conversation, message, churrasco, ServiceDay.Of(DateTimeOffset.UtcNow, tenant.Timezone).AddDays(-1));
        await context.SaveChangesAsync();
        return new TestBusiness(tenantId, channelId, whatsAppChannelId, tenant.GreetingText);
    }

    // The three payment buttons. Not in every business: the EF isolation test adds a Nequi of its own.
    public async Task AcceptTransfersAsync(DatabaseFixture db)
    {
        ArgumentNullException.ThrowIfNull(db);
        await using AppDbContext context = db.CreatePostgresContext(TenantId);
        context.PaymentMethods.AddRange(
            new PaymentMethod { Kind = PaymentKind.Nequi, AccountNumber = "300 000 0000", HolderName = "Negocio de prueba", IsEnabled = true, SortOrder = 1 },
            new PaymentMethod
            {
                Kind = PaymentKind.Bancolombia,
                AccountNumber = "000-000000-00",
                AccountType = AccountType.Savings,
                HolderName = "Negocio de prueba",
                IsEnabled = true,
                SortOrder = 2,
            });
        await context.SaveChangesAsync();
    }

    private static string WabaOf(Guid tenantId) => $"waba-{tenantId:N}";

    private static MenuOfferOption AddTodaysMenu(AppDbContext context, string timezone)
    {
        DateOnly today = ServiceDay.Of(DateTimeOffset.UtcNow, timezone);
        var menu = new DailyMenu
        {
            ServiceDate = today,
            Status = DailyMenuStatus.Published,
            OrdersUntil = new DateTimeOffset(today.AddDays(1).ToDateTime(TimeOnly.MinValue), Bogota).ToUniversalTime(),
        };
        var lunch = new MenuOffer
        {
            DailyMenuId = menu.Id,
            Name = "Almuerzo del día",
            Description = "Sopa de ajiaco, arroz, ensalada y jugo",
            Price = 14000,
            ChoiceLabel = "Seco",
            SortOrder = 1,
        };
        var churrascoOffer = new MenuOffer { DailyMenuId = menu.Id, Name = "Churrasco", Description = "Con papa criolla y ensalada", Price = 28000, SortOrder = 2 };
        Dish[] secos =
        [
            new() { Name = "Pollo guisado", Category = DishCategory.Main, Aliases = ["guiso de pollo"] },
            new() { Name = "Carne asada", Category = DishCategory.Main, Aliases = ["carne"] },
            new() { Name = "Pescado frito", Category = DishCategory.Main, Aliases = ["pescado"] },
        ];
        var churrasco = new Dish { Name = "Churrasco", Category = DishCategory.Main };
        context.Dishes.AddRange([.. secos, churrasco]);
        context.DailyMenus.Add(menu);
        context.MenuOffers.AddRange(lunch, churrascoOffer);
        context.MenuOfferOptions.AddRange([.. secos.Select(seco => new MenuOfferOption { OfferId = lunch.Id, DishId = seco.Id })]);
        return context.MenuOfferOptions.Add(new MenuOfferOption { OfferId = churrascoOffer.Id, DishId = churrasco.Id }).Entity;
    }

    private static void AddYesterdaysOrder(AppDbContext context, Conversation conversation, Message message, MenuOfferOption churrasco, DateOnly yesterday)
    {
        var counter = new OrderCounter { ServiceDate = yesterday };
        var order = new Order
        {
            Number = counter.Next(),
            ServiceDate = yesterday,
            CustomerId = conversation.CustomerId!.Value,
            ConversationId = conversation.Id,
            Modality = OrderModality.Pickup,
            CustomerName = "Cliente de prueba",
            PaymentMethod = PaymentKind.Nequi,
            Subtotal = 28000,
            Total = 28000,
        };
        order.Items.Add(new OrderItem { OptionId = churrasco.Id, OfferName = "Churrasco", OptionName = "Churrasco", UnitPrice = 28000, Quantity = 1 });
        order.Place(message.Id, message.CreatedAt);
        order.TakeReceipt(message.Id, Receipt, message.CreatedAt);
        context.OrderCounters.Add(counter);
        context.Orders.Add(order);
    }
}
