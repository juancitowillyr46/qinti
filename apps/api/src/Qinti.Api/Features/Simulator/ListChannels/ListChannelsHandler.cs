using Microsoft.EntityFrameworkCore;
using Qinti.Api.Infrastructure.Database;
using Qinti.Api.Infrastructure.Tenancy;

namespace Qinti.Api.Features.Simulator.ListChannels;

internal sealed class ListChannelsHandler(AppDbContext db, IServiceScopeFactory scopes)
{
    public async Task<ListChannelsResponse> Handle(CancellationToken ct)
    {
        var items = new List<SimulatorChannelResponse>();
        foreach (IGrouping<Guid, ResolvedChannel> business in (await db.ListSimulatorChannelsAsync(ct)).GroupBy(c => c.TenantId))
        {
            await using AsyncServiceScope scope = scopes.OpenTenantScope(business.Key);
            items.AddRange(await ChannelsOfAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>(), [.. business.Select(c => c.ChannelId)], ct));
        }

        return new ListChannelsResponse(items);
    }

    // Under RLS the agent's role reads only the business its scope has open: one business at a time.
    private static async Task<IEnumerable<SimulatorChannelResponse>> ChannelsOfAsync(AppDbContext business, Guid[] channelIds, CancellationToken ct)
    {
        string name = await business.Tenants.Select(t => t.Name).SingleAsync(ct);
        var members = await business.TenantMembers.ActiveWithARole()
            .OrderBy(m => m.Phone)
            .Select(m => new { m.Phone, m.DisplayName, Roles = m.Roles.Select(r => r.Role).ToList() })
            .ToListAsync(ct);
        var channels = await business.Channels
            .Where(c => channelIds.Contains(c.Id))
            .OrderBy(c => c.Id)
            .Select(c => new { c.Id, c.DisplayPhone })
            .ToListAsync(ct);
        List<SimulatorMemberResponse> memberResponses = [.. members.Select(m => new SimulatorMemberResponse(m.Phone, m.DisplayName, [.. m.Roles.Order()]))];
        return channels.Select(c => new SimulatorChannelResponse(c.Id, name, c.DisplayPhone, memberResponses));
    }
}
