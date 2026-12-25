using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Channels;
using Qinti.Api.Infrastructure.Database;
using Qinti.Api.Infrastructure.Tenancy;

namespace Qinti.Api.Features.Simulator.StreamMessages;

internal sealed class StreamMessagesHandler(AppDbContext db, TenantContext tenant, SimulatorStreams streams, IHostApplicationLifetime lifetime)
{
    private const string EventType = "message";

    public async Task<Result<IAsyncEnumerable<SseItem<OutboundMessage>>>> Handle(ChatQuery query, string? lastEventId, CancellationToken ct)
    {
        Result<Chat> chat = await db.OpenChatAsync(tenant, query, ct);
        return chat.IsSuccess
            ? Result<IAsyncEnumerable<SseItem<OutboundMessage>>>.Success(StreamAsync(chat.Value, lastEventId, ct))
            : chat.Error;
    }

    private async IAsyncEnumerable<SseItem<OutboundMessage>> StreamAsync(Chat chat, string? lastEventId, [EnumeratorCancellation] CancellationToken ct)
    {
        using SimulatorSubscription subscription = streams.Subscribe(chat.ChannelId, chat.Phone);
        using CancellationTokenRegistration endsWhenTheApiStops = lifetime.ApplicationStopping.Register(subscription.Complete);
        HashSet<Guid> sentAgain = [];
        foreach (OutboundMessage missed in await MissedSinceAsync(chat, lastEventId, ct))
        {
            sentAgain.Add(missed.Id);
            yield return ToEvent(missed);
        }

        await foreach (OutboundMessage message in subscription.ReadAllAsync(ct))
        {
            if (!sentAgain.Contains(message.Id))
            {
                yield return ToEvent(message);
            }
        }
    }

    // EventSource sends the id of the last event when it reconnects: what was sent meanwhile comes from the database.
    private async Task<List<OutboundMessage>> MissedSinceAsync(Chat chat, string? lastEventId, CancellationToken ct)
    {
        if (!Guid.TryParse(lastEventId, out Guid lastId))
        {
            return [];
        }

        IQueryable<Message> sent = db.MessagesOf(chat).AsNoTracking().Where(m => m.Direction == MessageDirection.Out);
        DateTimeOffset? lastSentAt = await sent.Where(m => m.Id == lastId).Select(m => (DateTimeOffset?)m.CreatedAt).SingleOrDefaultAsync(ct);
        if (lastSentAt is null)
        {
            return [];
        }

        List<Message> missed = await sent
            .Where(m => m.CreatedAt >= lastSentAt && m.Id != lastId)
            .OrderBy(m => m.CreatedAt).ThenBy(m => m.Id)
            .ToListAsync(ct);
        return [.. missed.Select(m => m.ToOutbound(chat.Phone))];
    }

    private static SseItem<OutboundMessage> ToEvent(OutboundMessage message) => new(message, EventType) { EventId = message.Id.ToString() };
}
