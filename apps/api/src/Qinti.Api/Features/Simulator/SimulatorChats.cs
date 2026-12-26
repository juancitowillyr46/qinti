using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Database;
using Qinti.Api.Infrastructure.Tenancy;

namespace Qinti.Api.Features.Simulator;

internal sealed record Chat(Guid ChannelId, string Phone);

internal static class SimulatorChats
{
    // Only test channels: from the simulator a business's real WhatsApp does not exist (docs/security.md 7).
    public static Task<ResolvedChannel?> FindSimulatorChannelAsync(this AppDbContext db, Guid channelId, CancellationToken ct) =>
        db.ResolveActiveChannelAsync(ChannelKind.Simulator, channelId.ToString(), wabaId: null, ct);

    // The request reads a single chat, so its own scope takes the business of the channel.
    public static async Task<Result<Chat>> OpenChatAsync(this AppDbContext db, TenantContext tenant, ChatQuery query, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tenant);
        ArgumentNullException.ThrowIfNull(query);
        ResolvedChannel? channel = await db.FindSimulatorChannelAsync(query.ChannelId!.Value, ct);
        if (channel is null)
        {
            return SimulatorErrors.ChannelNotFound;
        }

        tenant.Set(channel.TenantId);
        return new Chat(channel.ChannelId, PhoneNumber.Normalize(query.Phone)!);
    }

    public static IQueryable<Message> MessagesOf(this AppDbContext db, Chat chat) =>
        db.Messages.Where(m => db.Conversations.Any(c => c.Id == m.ConversationId && c.ChannelId == chat.ChannelId && c.Phone == chat.Phone));
}
