using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Tenancy;

namespace Qinti.Api.Infrastructure.Database;

public sealed class Order : ITenantEntity
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public int Number { get; set; }
    public DateOnly ServiceDate { get; set; }
    public Guid CustomerId { get; set; }
    public Guid ConversationId { get; set; }
    public OrderModality Modality { get; set; }
    public required string CustomerName { get; set; }
    public string? Address { get; set; }
    public OrderStatus Status { get; private set; }
    public PaymentKind PaymentMethod { get; set; }
    public int Subtotal { get; set; }
    public int DeliveryFee { get; set; }
    public int Total { get; set; }
    public DateTimeOffset? PaidAt { get; private set; }
    public Guid? CourierMemberId { get; private set; }
    public DateTimeOffset? ConfirmedAt { get; private set; }
    public DateTimeOffset? DeliveredAt { get; private set; }
    public ICollection<OrderItem> Items { get; } = [];
    public ICollection<OrderStatusChange> History { get; } = [];
    public PaymentReceipt? Receipt { get; private set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    // In cash it goes to the kitchen at once; by transfer, when the receipt arrives (decision 13).
    public void Place(Guid messageId, DateTimeOffset at) =>
        Enter(PaymentMethod == PaymentKind.Cash ? OrderStatus.InPreparation : OrderStatus.PendingPayment, messageId, at, memberId: null);

    // The receipt is taken without checking it: the owner matches the transfers with the bank once a day (decision 13).
    public void TakeReceipt(Guid messageId, byte[] image, DateTimeOffset at)
    {
        MoveTo(OrderStatus.InPreparation, messageId, at, memberId: null);
        PaidAt = at;
        Receipt = new PaymentReceipt { MessageId = messageId, Content = image, MimeType = InboundImage.MimeTypeOf(image)! };
    }

    // The customer cancels alone only before paying (decision 17).
    public void Cancel(Guid messageId, DateTimeOffset at) => MoveTo(OrderStatus.Cancelled, messageId, at, memberId: null);

    // The cashier's Listo (decision 18): a delivery goes with the courier the code chose, if there is one.
    public void MarkReady(Guid cashierId, Guid? courierId, Guid messageId, DateTimeOffset at)
    {
        MoveTo(OrderStatus.Ready, messageId, at, cashierId);
        CourierMemberId = courierId;
    }

    public void LeaveForDelivery(Guid courierId, Guid messageId, DateTimeOffset at) => MoveTo(OrderStatus.OutForDelivery, messageId, at, courierId);

    // In cash, whoever hands the order over collects it (decision 13).
    public void Deliver(Guid memberId, Guid messageId, DateTimeOffset at)
    {
        MoveTo(OrderStatus.Delivered, messageId, at, memberId);
        DeliveredAt = at;
        if (PaymentMethod == PaymentKind.Cash)
        {
            PaidAt = at;
        }
    }

    public bool CanMoveTo(OrderStatus status) => OrderTransitions.IsAllowed(Status, status, Modality);

    private void MoveTo(OrderStatus status, Guid messageId, DateTimeOffset at, Guid? memberId)
    {
        if (!CanMoveTo(status))
        {
            throw new InvalidOperationException($"Order {Id} cannot go from {Status} to {status}.");
        }

        Enter(status, messageId, at, memberId);
    }

    // A member's button names who changed it; the rest is the agent's.
    private void Enter(OrderStatus status, Guid messageId, DateTimeOffset at, Guid? memberId)
    {
        Status = status;
        if (status == OrderStatus.InPreparation)
        {
            ConfirmedAt = at;
        }

        History.Add(new OrderStatusChange
        {
            Status = status,
            Source = memberId is null ? OrderStatusSource.Agent : OrderStatusSource.Member,
            MemberId = memberId,
            MessageId = messageId,
            ChangedAt = at,
        });
    }
}

public sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("orders", t =>
        {
            t.HasCheckConstraint("ck_orders_number", "number > 0");
            t.HasCheckConstraint("ck_orders_modality", Check.InList<OrderModality>("modality"));
            t.HasCheckConstraint("ck_orders_address", $"address is not null or not ({Check.Is("modality", OrderModality.Delivery)})");
            t.HasCheckConstraint("ck_orders_status", Check.InList<OrderStatus>("status"));
            t.HasCheckConstraint("ck_orders_payment_method", Check.InList<PaymentKind>("payment_method"));
            t.HasCheckConstraint("ck_orders_amounts", "subtotal >= 0 and delivery_fee >= 0 and total = subtotal + delivery_fee");
        });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Customer>().WithMany()
            .HasForeignKey(x => new { x.TenantId, x.CustomerId })
            .HasPrincipalKey(c => new { c.TenantId, c.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Conversation>().WithMany()
            .HasForeignKey(x => new { x.TenantId, x.ConversationId })
            .HasPrincipalKey(c => new { c.TenantId, c.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TenantMember>().WithMany()
            .HasForeignKey(x => new { x.TenantId, x.CourierMemberId })
            .HasPrincipalKey(m => new { m.TenantId, m.Id })
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(x => x.Items).WithOne()
            .HasForeignKey(i => new { i.TenantId, i.OrderId })
            .HasPrincipalKey(o => new { o.TenantId, o.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(x => x.History).WithOne()
            .HasForeignKey(h => new { h.TenantId, h.OrderId })
            .HasPrincipalKey(o => new { o.TenantId, o.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Receipt).WithOne()
            .HasForeignKey<PaymentReceipt>(r => new { r.TenantId, r.OrderId })
            .HasPrincipalKey<Order>(o => new { o.TenantId, o.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.TenantId, x.ServiceDate, x.Number }).IsUnique();
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");
    }
}
