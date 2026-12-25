using Microsoft.EntityFrameworkCore;
using Qinti.Api.Domain;

namespace Qinti.Api.Infrastructure.Database;

// A member who writes to Qinti, with the roles of their number (decision 4).
internal sealed record TeamMember(Guid Id, string Name, IReadOnlyList<MemberRole> Roles)
{
    public bool Is(MemberRole role) => Roles.Contains(role);
}

internal sealed record Courier(Guid Id, string Name, string Phone, int OrdersToDeliver);

internal static class MemberQueries
{
    public static IQueryable<TenantMember> ActiveWithARole(this IQueryable<TenantMember> members) =>
        members.Where(m => m.Status == MemberStatus.Active && m.Roles.Any());

    public static IQueryable<TenantMember> ActiveWith(this IQueryable<TenantMember> members, MemberRole role) =>
        members.Where(m => m.Status == MemberStatus.Active && m.Roles.Any(r => r.Role == role));

    public static Task<TeamMember?> FindTeamMemberAsync(this IQueryable<TenantMember> members, string phone, CancellationToken ct) =>
        members.ActiveWithARole()
            .Where(m => m.Phone == phone)
            .Select(m => new TeamMember(m.Id, m.DisplayName, m.Roles.Select(r => r.Role).ToList()))
            .SingleOrDefaultAsync(ct);

    // The courier with the fewest orders of the day still to deliver (docs/courier-flow.md 2): with one, always that one.
    public static Task<Courier?> FindFreestCourierAsync(this AppDbContext db, DateOnly serviceDate, CancellationToken ct) =>
        db.TenantMembers.ActiveWith(MemberRole.Courier)
            .Select(m => new
            {
                Member = m,
                OrdersToDeliver = db.Orders.Count(o => o.CourierMemberId == m.Id && o.ServiceDate == serviceDate
                    && (o.Status == OrderStatus.Ready || o.Status == OrderStatus.OutForDelivery)),
            })
            .OrderBy(c => c.OrdersToDeliver)
            .ThenBy(c => c.Member.Id)
            .Select(c => new Courier(c.Member.Id, c.Member.DisplayName, c.Member.Phone, c.OrdersToDeliver))
            .FirstOrDefaultAsync(ct);
}
