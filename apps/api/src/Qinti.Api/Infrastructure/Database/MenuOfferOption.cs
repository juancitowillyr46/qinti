using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qinti.Api.Infrastructure.Tenancy;

namespace Qinti.Api.Infrastructure.Database;

public sealed class MenuOfferOption : ITenantEntity
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid OfferId { get; set; }
    public Guid DishId { get; set; }
    public Dish Dish { get; set; } = null!;
    public int ExtraPrice { get; set; }
    public int? Quota { get; set; }
    public int SoldCount { get; set; }
    public DateTimeOffset? SoldOutAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class MenuOfferOptionConfiguration : IEntityTypeConfiguration<MenuOfferOption>
{
    public void Configure(EntityTypeBuilder<MenuOfferOption> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("menu_offer_options", t =>
        {
            t.HasCheckConstraint("ck_menu_offer_options_extra_price", "extra_price >= 0");
            t.HasCheckConstraint("ck_menu_offer_options_quota", "quota >= 0");
            t.HasCheckConstraint("ck_menu_offer_options_sold_count", "sold_count >= 0");
        });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<MenuOffer>().WithMany(o => o.Options)
            .HasForeignKey(x => new { x.TenantId, x.OfferId })
            .HasPrincipalKey(o => new { o.TenantId, o.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Dish).WithMany()
            .HasForeignKey(x => new { x.TenantId, x.DishId })
            .HasPrincipalKey(d => new { d.TenantId, d.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.TenantId, x.OfferId, x.DishId }).IsUnique();
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");
    }
}
