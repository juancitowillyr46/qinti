using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qinti.Api.Infrastructure.Tenancy;

namespace Qinti.Api.Infrastructure.Database;

public enum MemberRole { Owner, Admin, Cashier, Courier }

public sealed class TenantMemberRole : ITenantEntity
{
    public Guid TenantId { get; set; }
    public Guid MemberId { get; set; }
    public MemberRole Role { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class TenantMemberRoleConfiguration : IEntityTypeConfiguration<TenantMemberRole>
{
    public void Configure(EntityTypeBuilder<TenantMemberRole> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("member_roles", t => t.HasCheckConstraint("ck_member_roles_role", Check.InList<MemberRole>("role")));
        builder.HasKey(x => new { x.MemberId, x.Role });
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
    }
}
