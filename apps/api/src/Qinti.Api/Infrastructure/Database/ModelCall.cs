using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qinti.Api.Infrastructure.Tenancy;

namespace Qinti.Api.Infrastructure.Database;

public sealed class ModelCall : ITenantEntity
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid ConversationId { get; set; }
    public Guid MessageId { get; set; }
    public required string Model { get; set; }
    public int? InputTokens { get; set; }
    public int? OutputTokens { get; set; }
    public int DurationMs { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class ModelCallConfiguration : IEntityTypeConfiguration<ModelCall>
{
    public void Configure(EntityTypeBuilder<ModelCall> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("model_calls", t =>
        {
            t.HasCheckConstraint("ck_model_calls_tokens", "input_tokens >= 0 and output_tokens >= 0");
            t.HasCheckConstraint("ck_model_calls_duration_ms", "duration_ms >= 0");
        });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Conversation>().WithMany()
            .HasForeignKey(x => new { x.TenantId, x.ConversationId })
            .HasPrincipalKey(c => new { c.TenantId, c.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Message>().WithMany()
            .HasForeignKey(x => new { x.TenantId, x.MessageId })
            .HasPrincipalKey(m => new { m.TenantId, m.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
