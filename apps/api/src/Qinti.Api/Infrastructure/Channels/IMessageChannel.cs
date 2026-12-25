using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Api.Infrastructure.Channels;

public interface IMessageChannel
{
    public ChannelKind Kind { get; }

    public Task SendAsync(Channel channel, OutboundMessage message, CancellationToken ct);
}
