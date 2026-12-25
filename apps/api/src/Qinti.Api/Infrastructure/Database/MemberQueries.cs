namespace Qinti.Api.Infrastructure.Database;

internal static class MemberQueries
{
    public static IQueryable<TenantMember> ActiveWithARole(this IQueryable<TenantMember> members) =>
        members.Where(m => m.Status == MemberStatus.Active && m.Roles.Any());
}
