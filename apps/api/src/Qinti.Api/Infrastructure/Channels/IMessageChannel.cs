using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Api.Infrastructure.Channels;

public interface IMessageChannel
{
    public ChannelKind Kind { get; }

    // False if the message could not be delivered: it stays FAILED, to be reviewed (docs/security.md 3, step 17).
    public Task<bool> SendAsync(Channel channel, OutboundMessage message, CancellationToken ct);
}
