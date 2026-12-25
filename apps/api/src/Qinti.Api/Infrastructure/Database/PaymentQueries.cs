using Microsoft.EntityFrameworkCore;

namespace Qinti.Api.Infrastructure.Database;

internal static class PaymentQueries
{
    public static Task<List<PaymentKind>> ListEnabledKindsAsync(this IQueryable<PaymentMethod> methods, CancellationToken ct) =>
        methods.Where(p => p.IsEnabled).OrderBy(p => p.SortOrder).Select(p => p.Kind).ToListAsync(ct);
}
