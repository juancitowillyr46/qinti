using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qinti.Api.Infrastructure.Tenancy;

namespace Qinti.Api.Infrastructure.Database;

public enum ConversationStatus { Active, Expired, Closed }

public sealed class Conversation : ITenantEntity
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid ChannelId { get; set; }
    public Channel Channel { get; set; } = null!;
    public required string Phone { get; set; }
    public Guid? CustomerId { get; set; }
    public ConversationStatus Status { get; set; } = ConversationStatus.Active;
    public string? Draft { get; set; }
    // Empty until the person writes, as in a chat Qinti opens with a comanda: WhatsApp's 24-hour window is then closed.
    public DateTimeOffset? LastInboundAt { get; set; }
    public DateTimeOffset LastActivityAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public void Received(DateTimeOffset at)
    {
        LastInboundAt = at;
        LastActivityAt = at;
    }
}

public sealed class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("conversations", t =>
        {
            t.HasCheckConstraint("ck_conversations_status", Check.InList<ConversationStatus>("status"));
            t.HasCheckConstraint("ck_conversations_phone", Check.E164("phone"));
        });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne(x => x.Channel).WithMany()
            .HasForeignKey(x => new { x.TenantId, x.ChannelId })
            .HasPrincipalKey(c => new { c.TenantId, c.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Customer>().WithMany()
            .HasForeignKey(x => new { x.TenantId, x.CustomerId })
            .HasPrincipalKey(c => new { c.TenantId, c.Id })
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.TenantId, x.ChannelId, x.Phone })
            .IsUnique()
            .HasFilter(Check.Is("status", ConversationStatus.Active))
            .HasDatabaseName("ux_conversations_one_active_per_phone");
        builder.Property(x => x.Draft).HasColumnType("jsonb");
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");
    }
}
