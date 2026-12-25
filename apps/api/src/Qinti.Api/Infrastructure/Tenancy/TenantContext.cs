namespace Qinti.Api.Infrastructure.Tenancy;

public sealed class TenantContext
{
    public Guid? TenantId { get; private set; }

    public void Set(Guid tenantId)
    {
        if (TenantId is not null && TenantId != tenantId)
        {
            throw new InvalidOperationException("This scope already belongs to another business: open a new scope for each message.");
        }

        TenantId = tenantId;
    }
}
