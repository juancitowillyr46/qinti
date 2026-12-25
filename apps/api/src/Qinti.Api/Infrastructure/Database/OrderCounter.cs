using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qinti.Api.Infrastructure.Tenancy;

namespace Qinti.Api.Infrastructure.Database;

// The number of the day that the customer and the cashier see: #1 again every day (docs/data-model.md 3).
public sealed class OrderCounter : ITenantEntity
{
    public Guid TenantId { get; set; }
    public DateOnly ServiceDate { get; set; }
    public int LastNumber { get; private set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public int Next() => ++LastNumber;
}

public sealed class OrderCounterConfiguration : IEntityTypeConfiguration<OrderCounter>
{
    public void Configure(EntityTypeBuilder<OrderCounter> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("order_counters", t => t.HasCheckConstraint("ck_order_counters_last_number", "last_number > 0"));
        builder.HasKey(x => new { x.TenantId, x.ServiceDate });
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");
    }
}
