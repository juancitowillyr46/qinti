using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Qinti.Api.Infrastructure.Tenancy;

internal sealed class TenantSaveChangesInterceptor(TenantContext tenantContext) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        KeepChangesInsideTheBusiness(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        KeepChangesInsideTheBusiness(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void KeepChangesInsideTheBusiness(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        foreach (EntityEntry<ITenantEntity> entry in context.ChangeTracker.Entries<ITenantEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.TenantId = CurrentTenantId();
                    break;
                case EntityState.Modified or EntityState.Deleted:
                    RejectRowOfAnotherBusiness(entry);
                    break;
            }
        }
    }

    private Guid CurrentTenantId() =>
        tenantContext.TenantId
            ?? throw new InvalidOperationException("There is no business in the context: open it from the message's channel before saving.");

    private void RejectRowOfAnotherBusiness(EntityEntry<ITenantEntity> entry)
    {
        PropertyEntry<ITenantEntity, Guid> rowTenantId = entry.Property(e => e.TenantId);
        bool belongsToAnother = rowTenantId.OriginalValue != CurrentTenantId();
        bool movedToAnother = rowTenantId.CurrentValue != rowTenantId.OriginalValue;
        if (belongsToAnother || movedToAnother)
        {
            throw new InvalidOperationException("The row belongs to another business, or its TenantId changed.");
        }
    }
}
