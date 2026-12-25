using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qinti.Api.Infrastructure.Tenancy;

namespace Qinti.Api.Infrastructure.Database;

public sealed class MenuOffer : ITenantEntity
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid DailyMenuId { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public int Price { get; set; }
    public string? ChoiceLabel { get; set; }
    public int SortOrder { get; set; }
    public ICollection<MenuOfferOption> Options { get; } = [];
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class MenuOfferConfiguration : IEntityTypeConfiguration<MenuOffer>
{
    public void Configure(EntityTypeBuilder<MenuOffer> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("menu_offers", t => t.HasCheckConstraint("ck_menu_offers_price", "price >= 0"));
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<DailyMenu>().WithMany(m => m.Offers)
            .HasForeignKey(x => new { x.TenantId, x.DailyMenuId })
            .HasPrincipalKey(m => new { m.TenantId, m.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");
    }
}
