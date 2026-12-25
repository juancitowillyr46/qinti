using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Qinti.Api.Infrastructure.Database;

public enum TenantStatus { Active, Suspended }

public sealed class Tenant
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public required string Name { get; set; }
    public TenantStatus Status { get; set; } = TenantStatus.Active;
    public required string Timezone { get; set; }
    public required string GreetingText { get; set; }
    public int DeliveryFee { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("tenants", t =>
        {
            t.HasCheckConstraint("ck_tenants_status", Check.InList<TenantStatus>("status"));
            t.HasCheckConstraint("ck_tenants_delivery_fee", "delivery_fee >= 0");
        });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");
    }
}
