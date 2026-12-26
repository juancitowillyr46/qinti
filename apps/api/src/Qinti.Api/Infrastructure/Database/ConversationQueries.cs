using Microsoft.EntityFrameworkCore;

namespace Qinti.Api.Infrastructure.Database;

internal static class ConversationQueries
{
    // A number has one active conversation per channel (ux_conversations_one_active_per_phone): the one it writes in,
    // and the one Qinti writes in to the cashier or the courier.
    public static async Task<Conversation> FindOrStartAsync(this DbSet<Conversation> conversations, Guid channelId, string phone, CancellationToken ct) =>
        await conversations.SingleOrDefaultAsync(c => c.ChannelId == channelId && c.Status == ConversationStatus.Active && c.Phone == phone, ct)
            ?? conversations.Add(new Conversation { ChannelId = channelId, Phone = phone }).Entity;

    // Each number gets its messages in the chat where it last wrote to the business, on whichever channel; a number that
    // never wrote gets them on the channel of the message answered (docs/architecture.md 7).
    public static async Task<Dictionary<string, Conversation>> FindWhereTheyLastWroteAsync(
        this DbSet<Conversation> conversations, Channel answeredOn, IReadOnlyCollection<string> phones, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(answeredOn);
        List<Conversation> active = await conversations.Include(c => c.Channel)
            .Where(c => c.Status == ConversationStatus.Active && phones.Contains(c.Phone))
            .ToListAsync(ct);
        var chats = new Dictionary<string, Conversation>(StringComparer.Ordinal);
        foreach (string phone in phones)
        {
            Conversation[] theirs = [.. active.Where(c => c.Phone == phone)];
            chats[phone] = theirs.Where(c => c.LastInboundAt is not null).MaxBy(c => c.LastInboundAt)
                ?? theirs.SingleOrDefault(c => c.ChannelId == answeredOn.Id)
                ?? conversations.Add(new Conversation { ChannelId = answeredOn.Id, Channel = answeredOn, Phone = phone }).Entity;
        }

        return chats;
    }
}
