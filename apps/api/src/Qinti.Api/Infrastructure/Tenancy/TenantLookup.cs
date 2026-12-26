using Microsoft.EntityFrameworkCore;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Api.Infrastructure.Tenancy;

internal sealed record ResolvedChannel(Guid TenantId, Guid ChannelId);

internal sealed record PendingConversation(Guid TenantId, Guid ConversationId);

// The reads allowed before the business is known (docs/security.md 2): security definer functions that return only ids.
internal static class TenantLookup
{
    private static readonly string ActiveChannel = UpperSnake.ToCode(nameof(ChannelStatus.Active));
    private static readonly string ActiveTenant = UpperSnake.ToCode(nameof(TenantStatus.Active));

    // A WhatsApp channel is also checked by its WABA, which comes in Meta's signed notification; a test channel has none.
    public static Task<ResolvedChannel?> ResolveActiveChannelAsync(this AppDbContext db, ChannelKind kind, string externalId, string? wabaId, CancellationToken ct)
    {
        string kindCode = UpperSnake.ToCode(kind.ToString());
        return db.Database.SqlQuery<ResolvedChannel>($"""
            select tenant_id, channel_id from public.resolve_channel({kindCode}, {externalId}, {wabaId})
            where channel_status = {ActiveChannel} and tenant_status = {ActiveTenant}
            """).SingleOrDefaultAsync(ct);
    }

    public static Task<List<ResolvedChannel>> ListSimulatorChannelsAsync(this AppDbContext db, CancellationToken ct) =>
        db.Database.SqlQuery<ResolvedChannel>($"select tenant_id, channel_id from public.list_simulator_channels()").ToListAsync(ct);

    public static Task<List<PendingConversation>> ListPendingConversationsAsync(this AppDbContext db, CancellationToken ct) =>
        db.Database.SqlQuery<PendingConversation>($"select tenant_id, conversation_id from public.list_pending_conversations()").ToListAsync(ct);
}
