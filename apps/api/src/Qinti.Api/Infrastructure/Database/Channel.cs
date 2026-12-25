using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qinti.Api.Infrastructure.Tenancy;

namespace Qinti.Api.Infrastructure.Database;

public enum ChannelKind { Whatsapp, Simulator }

public enum ChannelStatus { Active, Disabled }

public sealed class Channel : ITenantEntity
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public ChannelKind Kind { get; set; }
    public required string ExternalId { get; set; }
    public string? WabaId { get; set; }
    public required string DisplayPhone { get; set; }
    public ChannelStatus Status { get; set; } = ChannelStatus.Active;
    public string? AccessTokenRef { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class ChannelConfiguration : IEntityTypeConfiguration<Channel>
{
    // resolve_channel finds a test channel by the id the simulator sends.
    private static readonly string SimulatorExternalIdIsItsId =
        $"kind <> '{UpperSnake.ToCode(nameof(ChannelKind.Simulator))}' or external_id = id::text";

    public void Configure(EntityTypeBuilder<Channel> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("channels", t =>
        {
            t.HasCheckConstraint("ck_channels_kind", Check.InList<ChannelKind>("kind"));
            t.HasCheckConstraint("ck_channels_status", Check.InList<ChannelStatus>("status"));
            t.HasCheckConstraint("ck_channels_display_phone", Check.E164("display_phone"));
            t.HasCheckConstraint("ck_channels_simulator_external_id", SimulatorExternalIdIsItsId);
        });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasIndex(x => x.ExternalId).IsUnique();
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");
    }
}
