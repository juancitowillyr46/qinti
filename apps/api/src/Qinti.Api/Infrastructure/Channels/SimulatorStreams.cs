using Qinti.Api.Domain;

namespace Qinti.Api.Infrastructure.Channels;

// The live messages of each simulator phone, in memory: enough for one instance, which is all the simulator runs on.
internal sealed class SimulatorStreams
{
    private readonly Lock _lock = new();
    private readonly Dictionary<(Guid ChannelId, string Phone), List<SimulatorSubscription>> _subscriptions = [];

    public SimulatorSubscription Subscribe(Guid channelId, string phone)
    {
        var subscription = new SimulatorSubscription(this, (channelId, phone));
        lock (_lock)
        {
            if (!_subscriptions.TryGetValue(subscription.Key, out List<SimulatorSubscription>? phoneSubscriptions))
            {
                _subscriptions[subscription.Key] = phoneSubscriptions = [];
            }

            phoneSubscriptions.Add(subscription);
        }

        return subscription;
    }

    public void Publish(Guid channelId, OutboundMessage message)
    {
        lock (_lock)
        {
            if (_subscriptions.TryGetValue((channelId, message.To), out List<SimulatorSubscription>? phoneSubscriptions))
            {
                phoneSubscriptions.ForEach(subscription => subscription.Deliver(message));
            }
        }
    }

    internal void Unsubscribe(SimulatorSubscription subscription)
    {
        lock (_lock)
        {
            if (_subscriptions.TryGetValue(subscription.Key, out List<SimulatorSubscription>? phoneSubscriptions)
                && phoneSubscriptions.Remove(subscription) && phoneSubscriptions.Count == 0)
            {
                _subscriptions.Remove(subscription.Key);
            }
        }
    }
}

internal sealed class SimulatorSubscription(SimulatorStreams streams, (Guid ChannelId, string Phone) key) : IDisposable
{
    private readonly System.Threading.Channels.Channel<OutboundMessage> _messages =
        System.Threading.Channels.Channel.CreateUnbounded<OutboundMessage>(new() { SingleReader = true });

    public (Guid ChannelId, string Phone) Key { get; } = key;

    public IAsyncEnumerable<OutboundMessage> ReadAllAsync(CancellationToken ct) => _messages.Reader.ReadAllAsync(ct);

    public void Deliver(OutboundMessage message) => _messages.Writer.TryWrite(message);

    public void Complete() => _messages.Writer.TryComplete();

    public void Dispose()
    {
        streams.Unsubscribe(this);
        Complete();
    }
}
