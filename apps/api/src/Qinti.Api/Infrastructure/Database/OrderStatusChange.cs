using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Tenancy;

namespace Qinti.Api.Infrastructure.Database;

public enum OrderStatusSource { Agent, Member, System }

public sealed class OrderStatusChange : ITenantEntity
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid OrderId { get; set; }
    public OrderStatus Status { get; set; }
    public DateTimeOffset ChangedAt { get; set; }
    public OrderStatusSource Source { get; set; }
    public Guid? MemberId { get; set; }
    public Guid? MessageId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class OrderStatusChangeConfiguration : IEntityTypeConfiguration<OrderStatusChange>
{
    public void Configure(EntityTypeBuilder<OrderStatusChange> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("order_status_history", t =>
        {
            t.HasCheckConstraint("ck_order_status_history_status", Check.InList<OrderStatus>("status"));
            t.HasCheckConstraint("ck_order_status_history_source", Check.InList<OrderStatusSource>("source"));
        });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<TenantMember>().WithMany()
            .HasForeignKey(x => new { x.TenantId, x.MemberId })
            .HasPrincipalKey(m => new { m.TenantId, m.Id })
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Message>().WithMany()
            .HasForeignKey(x => new { x.TenantId, x.MessageId })
            .HasPrincipalKey(m => new { m.TenantId, m.Id })
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
    }
}
