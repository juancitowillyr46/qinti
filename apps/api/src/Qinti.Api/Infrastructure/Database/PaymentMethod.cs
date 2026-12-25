using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qinti.Api.Infrastructure.Tenancy;

namespace Qinti.Api.Infrastructure.Database;

public enum PaymentKind { Nequi, Bancolombia, Cash }

public enum AccountType { Savings, Checking }

public sealed class PaymentMethod : ITenantEntity
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public PaymentKind Kind { get; set; }
    public string? AccountNumber { get; set; }
    public AccountType? AccountType { get; set; }
    public string? HolderName { get; set; }
    public bool IsEnabled { get; set; }
    public int SortOrder { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class PaymentMethodConfiguration : IEntityTypeConfiguration<PaymentMethod>
{
    public void Configure(EntityTypeBuilder<PaymentMethod> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("payment_methods", t =>
        {
            t.HasCheckConstraint("ck_payment_methods_kind", Check.InList<PaymentKind>("kind"));
            t.HasCheckConstraint("ck_payment_methods_account_type", Check.InList<AccountType>("account_type"));
            t.HasCheckConstraint("ck_payment_methods_transfer_account", $"{Check.Is("kind", PaymentKind.Cash)} or (account_number is not null and holder_name is not null)");
            t.HasCheckConstraint("ck_payment_methods_bank_account_type", $"account_type is not null or not ({Check.Is("kind", PaymentKind.Bancolombia)})");
        });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasIndex(x => new { x.TenantId, x.Kind }).IsUnique();
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");
    }
}
