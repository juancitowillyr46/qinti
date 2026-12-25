using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qinti.Api.Infrastructure.Tenancy;

namespace Qinti.Api.Infrastructure.Database;

public enum DailyMenuStatus { Draft, Published, Closed }

public sealed class DailyMenu : ITenantEntity
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public DateOnly ServiceDate { get; set; }
    public DailyMenuStatus Status { get; set; } = DailyMenuStatus.Draft;
    public DateTimeOffset OrdersUntil { get; set; }
    public string? SourceImagePath { get; set; }
    public ICollection<MenuOffer> Offers { get; } = [];
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class DailyMenuConfiguration : IEntityTypeConfiguration<DailyMenu>
{
    public void Configure(EntityTypeBuilder<DailyMenu> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("daily_menus", t => t.HasCheckConstraint("ck_daily_menus_status", Check.InList<DailyMenuStatus>("status")));
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasIndex(x => new { x.TenantId, x.ServiceDate }).IsUnique();
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");
    }
}
