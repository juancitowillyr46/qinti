using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Tenancy;

namespace Qinti.Api.Infrastructure.Database;

// The image itself is kept here, under the RLS of its business, and not in Supabase Storage: its API would need
// service_role, which the agent never uses (founder's decision, 2026-12-25).
public sealed class PaymentReceipt : ITenantEntity
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid OrderId { get; set; }
    public Guid MessageId { get; set; }
    public required byte[] Content { get; set; }
    public required string MimeType { get; set; }
    public int SizeBytes { get; private set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class PaymentReceiptConfiguration : IEntityTypeConfiguration<PaymentReceipt>
{
    public void Configure(EntityTypeBuilder<PaymentReceipt> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("payment_receipts", t =>
        {
            t.HasCheckConstraint("ck_payment_receipts_mime_type", $"mime_type in ('{InboundImage.Jpeg}', '{InboundImage.Png}')");
            t.HasCheckConstraint("ck_payment_receipts_size_bytes", $"size_bytes between 1 and {InboundImage.MaxBytes}");
        });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Message>().WithMany()
            .HasForeignKey(x => new { x.TenantId, x.MessageId })
            .HasPrincipalKey(m => new { m.TenantId, m.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.SizeBytes).HasComputedColumnSql("octet_length(content)", stored: true);
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
    }
}
