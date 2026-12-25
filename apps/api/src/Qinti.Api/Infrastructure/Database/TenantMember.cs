using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qinti.Api.Infrastructure.Tenancy;

namespace Qinti.Api.Infrastructure.Database;

public enum MemberStatus { Active, Disabled }

public sealed class TenantMember : ITenantEntity
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public required string Phone { get; set; }
    public required string DisplayName { get; set; }
    public MemberStatus Status { get; set; } = MemberStatus.Active;
    public Guid? UserId { get; set; }
    public ICollection<TenantMemberRole> Roles { get; } = [];
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class TenantMemberConfiguration : IEntityTypeConfiguration<TenantMember>
{
    public void Configure(EntityTypeBuilder<TenantMember> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("tenant_members", t =>
        {
            t.HasCheckConstraint("ck_tenant_members_status", Check.InList<MemberStatus>("status"));
            t.HasCheckConstraint("ck_tenant_members_phone", Check.E164("phone"));
        });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasIndex(x => new { x.TenantId, x.Phone }).IsUnique();
        builder.HasMany(x => x.Roles).WithOne()
            .HasForeignKey(r => new { r.TenantId, r.MemberId })
            .HasPrincipalKey(m => new { m.TenantId, m.Id })
            .OnDelete(DeleteBehavior.Cascade);
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");
    }
}
