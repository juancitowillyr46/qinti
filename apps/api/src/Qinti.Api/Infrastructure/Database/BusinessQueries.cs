using Microsoft.EntityFrameworkCore;
using Qinti.Api.Domain;

namespace Qinti.Api.Infrastructure.Database;

internal sealed record Business(string Name, string Timezone, int DeliveryFee)
{
    public DateOnly Today(DateTimeOffset now) => ServiceDay.Of(now, Timezone);
}

internal static class BusinessQueries
{
    public static Task<Business> ReadBusinessAsync(this IQueryable<Tenant> tenants, CancellationToken ct) =>
        tenants.Select(t => new Business(t.Name, t.Timezone, t.DeliveryFee)).SingleAsync(ct);
}
