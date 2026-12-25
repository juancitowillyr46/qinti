using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qinti.Api.Infrastructure.Tenancy;

namespace Qinti.Api.Infrastructure.Database;

public sealed class ToolCall : ITenantEntity
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid ConversationId { get; set; }
    public Guid MessageId { get; set; }
    public required string ToolName { get; set; }
    public required string Arguments { get; set; }
    public required string Result { get; set; }
    public bool IsError { get; set; }
    public int DurationMs { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class ToolCallConfiguration : IEntityTypeConfiguration<ToolCall>
{
    public void Configure(EntityTypeBuilder<ToolCall> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("tool_calls", t => t.HasCheckConstraint("ck_tool_calls_duration_ms", "duration_ms >= 0"));
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Conversation>().WithMany()
            .HasForeignKey(x => new { x.TenantId, x.ConversationId })
            .HasPrincipalKey(c => new { c.TenantId, c.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Message>().WithMany()
            .HasForeignKey(x => new { x.TenantId, x.MessageId })
            .HasPrincipalKey(m => new { m.TenantId, m.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.Arguments).HasColumnType("jsonb");
        builder.Property(x => x.Result).HasColumnType("jsonb");
    }
}
