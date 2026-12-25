namespace Qinti.Api.Infrastructure.Tenancy;

internal static class TenantScopes
{
    // A new scope per message or per business: a scope that already belongs to a business never takes another one.
    public static AsyncServiceScope OpenTenantScope(this IServiceScopeFactory scopes, Guid tenantId)
    {
        AsyncServiceScope scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TenantContext>().Set(tenantId);
        return scope;
    }
}
