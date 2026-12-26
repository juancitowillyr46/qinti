using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Api.Infrastructure.Channels;

internal sealed class SimulatorChannel(SimulatorStreams streams) : IMessageChannel
{
    public ChannelKind Kind => ChannelKind.Simulator;

    public Task<bool> SendAsync(Channel channel, OutboundMessage message, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(channel);
        streams.Publish(channel.Id, message);
        return Task.FromResult(true);
    }
}
