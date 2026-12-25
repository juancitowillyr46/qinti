using Qinti.Api.Agent;
using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Database;
using Qinti.Api.Infrastructure.Tenancy;

namespace Qinti.Api.Features.Simulator.SendMessage;

internal sealed class SendMessageHandler(AppDbContext db, Inbox inbox)
{
    public async Task<Result<SendMessageResponse>> Handle(SendMessageRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        ResolvedChannel? channel = await db.FindSimulatorChannelAsync(request.ChannelId!.Value, ct);
        if (channel is null)
        {
            return SimulatorErrors.ChannelNotFound;
        }

        var inbound = new InboundMessage(
            PhoneNumber.Normalize(request.From)!, request.ExternalId!, KindOf(request.Type!.Value), request.Text, request.ButtonId, request.Image);
        ReceivedMessage message = await inbox.ReceiveAsync(channel, inbound, ct);
        return new SendMessageResponse(message.Id, message.Status);
    }

    private static MessageKind KindOf(SimulatorMessageType type) => type switch
    {
        SimulatorMessageType.Text => MessageKind.Text,
        SimulatorMessageType.ButtonReply => MessageKind.ButtonReply,
        SimulatorMessageType.ListReply => MessageKind.ListReply,
        SimulatorMessageType.Image => MessageKind.Image,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
    };
}
