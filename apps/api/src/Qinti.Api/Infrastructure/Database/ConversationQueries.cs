using Microsoft.EntityFrameworkCore;

namespace Qinti.Api.Infrastructure.Database;

internal static class ConversationQueries
{
    // A number has one active conversation per channel (ux_conversations_one_active_per_phone): the one it writes in,
    // and the one Qinti writes in to the cashier or the courier.
    public static async Task<Conversation> FindOrStartAsync(this DbSet<Conversation> conversations, Guid channelId, string phone, CancellationToken ct) =>
        (await conversations.FindOrStartAsync(channelId, [phone], ct))[phone];

    public static async Task<Dictionary<string, Conversation>> FindOrStartAsync(
        this DbSet<Conversation> conversations, Guid channelId, IReadOnlyCollection<string> phones, CancellationToken ct)
    {
        Dictionary<string, Conversation> chats = await conversations
            .Where(c => c.ChannelId == channelId && c.Status == ConversationStatus.Active && phones.Contains(c.Phone))
            .ToDictionaryAsync(c => c.Phone, StringComparer.Ordinal, ct);
        foreach (string phone in phones.Where(phone => !chats.ContainsKey(phone)))
        {
            chats[phone] = conversations.Add(new Conversation { ChannelId = channelId, Phone = phone }).Entity;
        }

        return chats;
    }
}
