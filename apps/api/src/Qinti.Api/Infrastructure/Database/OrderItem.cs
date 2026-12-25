using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qinti.Api.Infrastructure.Tenancy;

namespace Qinti.Api.Infrastructure.Database;

// Copies of the names and prices of the moment: changing the menu does not change old orders (docs/data-model.md 3).
public sealed class OrderItem : ITenantEntity
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid OrderId { get; set; }
    public Guid OptionId { get; set; }
    public required string OfferName { get; set; }
    public required string OptionName { get; set; }
    public int UnitPrice { get; set; }
    public int ExtraPrice { get; set; }
    public int Quantity { get; set; }
    public string? Notes { get; set; }
    public int LineTotal { get; private set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("order_items", t =>
        {
            t.HasCheckConstraint("ck_order_items_prices", "unit_price >= 0 and extra_price >= 0");
            t.HasCheckConstraint("ck_order_items_quantity", "quantity > 0");
        });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<MenuOfferOption>().WithMany()
            .HasForeignKey(x => new { x.TenantId, x.OptionId })
            .HasPrincipalKey(o => new { o.TenantId, o.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.LineTotal).HasComputedColumnSql("(unit_price + extra_price) * quantity", stored: true);
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
    }
}
