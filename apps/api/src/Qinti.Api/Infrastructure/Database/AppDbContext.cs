using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Qinti.Api.Infrastructure.Tenancy;

namespace Qinti.Api.Infrastructure.Database;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options, TenantContext tenantContext) : DbContext(options)
{
    private const string TenantFilter = "Tenant";

    public DbSet<Tenant> Tenants => Set<Tenant>();

    public DbSet<TenantMember> TenantMembers => Set<TenantMember>();

    public DbSet<Channel> Channels => Set<Channel>();

    public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();

    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<Conversation> Conversations => Set<Conversation>();

    public DbSet<Message> Messages => Set<Message>();

    public DbSet<Dish> Dishes => Set<Dish>();

    public DbSet<DailyMenu> DailyMenus => Set<DailyMenu>();

    public DbSet<MenuOffer> MenuOffers => Set<MenuOffer>();

    public DbSet<MenuOfferOption> MenuOfferOptions => Set<MenuOfferOption>();

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    public DbSet<OrderStatusChange> OrderStatusChanges => Set<OrderStatusChange>();

    public DbSet<OrderCounter> OrderCounters => Set<OrderCounter>();

    public DbSet<PaymentReceipt> PaymentReceipts => Set<PaymentReceipt>();

    public DbSet<ToolCall> ToolCalls => Set<ToolCall>();

    public DbSet<ModelCall> ModelCalls => Set<ModelCall>();

    internal Guid? CurrentTenantId => tenantContext.TenantId;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        StoreEnumsAsUpperSnakeText(modelBuilder);
        KeepEachBusinessApart(modelBuilder);
    }

    private static void StoreEnumsAsUpperSnakeText(ModelBuilder modelBuilder)
    {
        foreach (IMutableProperty property in modelBuilder.Model.GetEntityTypes().SelectMany(t => t.GetProperties()))
        {
            Type enumType = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
            if (enumType.IsEnum)
            {
                property.SetValueConverter((ValueConverter)Activator.CreateInstance(typeof(UpperSnakeEnumConverter<>).MakeGenericType(enumType))!);
            }
        }
    }

    private void KeepEachBusinessApart(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Tenant>().HasQueryFilter(TenantFilter, t => t.Id == CurrentTenantId);
        foreach (IMutableEntityType entityType in modelBuilder.Model.GetEntityTypes().Where(t => typeof(ITenantEntity).IsAssignableFrom(t.ClrType)))
        {
            EntityTypeBuilder entity = modelBuilder.Entity(entityType.ClrType);
            entity.HasQueryFilter(TenantFilter, BelongsToCurrentTenant(entityType.ClrType));
            entity.HasOne(typeof(Tenant)).WithMany().HasForeignKey(nameof(ITenantEntity.TenantId)).OnDelete(DeleteBehavior.Restrict);
            entity.Property(nameof(ITenantEntity.TenantId)).IsConcurrencyToken();
            if (entityType.FindPrimaryKey() is { Properties: [IMutableProperty id] })
            {
                entity.HasAlternateKey(nameof(ITenantEntity.TenantId), id.Name);
            }
        }
    }

    private LambdaExpression BelongsToCurrentTenant(Type entityType)
    {
        ParameterExpression entity = Expression.Parameter(entityType, "e");
        Expression tenantId = Expression.Convert(Expression.Property(entity, nameof(ITenantEntity.TenantId)), typeof(Guid?));
        Expression current = Expression.Property(Expression.Constant(this), nameof(CurrentTenantId));
        return Expression.Lambda(Expression.Equal(tenantId, current), entity);
    }
}
