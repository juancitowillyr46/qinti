using Microsoft.EntityFrameworkCore;
using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Api.Agent;

// What a member of the team writes or taps (decision 4): the buttons of each order and the owner's "¿Cómo va el 17?".
// The model never sees it. The code answers in the serializable transaction that saves the answer, because the cashier
// and the courier can tap at once, or twice, and each tap is checked again for role, business and status
// (docs/security.md 5).
internal sealed partial class MemberDesk(AppDbContext db, TimeProvider clock, ILogger<MemberDesk> logger)
{
    public async Task<IReadOnlyList<OutboundMessage>> AnswerAsync(Conversation conversation, Message message, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(conversation);
        ArgumentNullException.ThrowIfNull(message);
        // Read again here, and not where the message was routed: the role counts in the transaction that changes the order.
        TeamMember? member = await db.TenantMembers.FindTeamMemberAsync(conversation.Phone, ct);
        if (member is null)
        {
            return [];
        }

        return message.Kind switch
        {
            MessageKind.ButtonReply when OrderButtons.Tapped(message.ReadPayload().ButtonId) is { } tap => await TapAsync(member, conversation.Phone, tap, message, ct),
            MessageKind.Text when member.Is(MemberRole.Admin) && Spanish.AsksStatusOfOrder(message.Body ?? "") is int number =>
                await StatusAsync(conversation.Phone, number, ct),
            MessageKind.Text => Replies(orderId: null, (conversation.Phone, member.Is(MemberRole.Admin) ? MemberReplies.AskAboutAnOrder : MemberReplies.ButtonsOnly, null)),
            _ => [],
        };
    }

    // An order of another business is not found, a button of another role does nothing, and one tapped late or twice
    // only says where the order is.
    private async Task<IReadOnlyList<OutboundMessage>> TapAsync(TeamMember member, string phone, OrderTap tap, Message message, CancellationToken ct)
    {
        Order? order = await db.Orders.SingleOrDefaultAsync(o => o.Id == tap.OrderId, ct);
        if (order is null || !MayMove(member, order, tap.Target))
        {
            return [];
        }

        if (!order.CanMoveTo(tap.Target))
        {
            return Replies(order.Id, (phone, MemberReplies.AlreadyMoved(order), null));
        }

        DateTimeOffset now = clock.GetUtcNow();
        switch (tap.Target)
        {
            case OrderStatus.Ready when order.Modality == OrderModality.Pickup:
                order.MarkReady(member.Id, courierId: null, message.Id, now);
                return Replies(
                    order.Id,
                    (phone, MemberReplies.ReadyForPickup(order), OrderButtons.Deliver(order)),
                    (await CustomerPhoneAsync(order, ct), OrderReplies.ReadyForPickup(order), null));
            case OrderStatus.Ready:
                return await PassToACourierAsync(member, phone, order, message, now, ct);
            case OrderStatus.OutForDelivery:
                order.LeaveForDelivery(member.Id, message.Id, now);
                return Replies(
                    order.Id,
                    (phone, MemberReplies.OnTheWay(order), OrderButtons.Deliver(order)),
                    (await CustomerPhoneAsync(order, ct), OrderReplies.OnTheWay(order), null));
            case OrderStatus.Delivered:
                order.Deliver(member.Id, message.Id, now);
                return Replies(
                    order.Id,
                    (phone, MemberReplies.Delivered(order, member), null),
                    (await CustomerPhoneAsync(order, ct), OrderReplies.Delivered(order), null));
            default:
                throw new ArgumentOutOfRangeException(nameof(tap), tap.Target, null);
        }
    }

    // Listo is the cashier's (decision 18), and so is handing a pickup over at the counter; leaving and delivering are
    // the courier's who has the order.
    private static bool MayMove(TeamMember member, Order order, OrderStatus target) => (target, order.Modality) switch
    {
        (OrderStatus.Ready, _) or (OrderStatus.Delivered, OrderModality.Pickup) => member.Is(MemberRole.Cashier),
        (OrderStatus.OutForDelivery or OrderStatus.Delivered, OrderModality.Delivery) => member.Is(MemberRole.Courier) && order.CourierMemberId == member.Id,
        _ => false,
    };

    // The code picks the courier, never the model (docs/courier-flow.md 2). The customer hears from the courier's
    // "Salí con el pedido", not from the kitchen.
    private async Task<IReadOnlyList<OutboundMessage>> PassToACourierAsync(
        TeamMember cashier, string phone, Order order, Message message, DateTimeOffset now, CancellationToken ct)
    {
        Courier? courier = await db.FindFreestCourierAsync(order.ServiceDate, ct);
        order.MarkReady(cashier.Id, courier?.Id, message.Id, now);
        if (courier is null)
        {
            LogNoCourier(logger, order.Id);
            return Replies(order.Id, (phone, MemberReplies.NoCourier(order), null));
        }

        await db.Entry(order).Collection(o => o.Items).LoadAsync(ct);
        return Replies(
            order.Id,
            (phone, MemberReplies.PassedToCourier(order, courier), null),
            (courier.Phone, MemberReplies.ToDeliver(order), OrderButtons.LeaveForDelivery(order)));
    }

    // Only reads: the owner's question changes nothing (docs/architecture.md 5).
    private async Task<IReadOnlyList<OutboundMessage>> StatusAsync(string phone, int number, CancellationToken ct)
    {
        Business business = await db.Tenants.ReadBusinessAsync(ct);
        OrderProgress? order = await db.FindTodaysOrderAsync(business.Today(clock.GetUtcNow()), number, ct);
        return order is null
            ? Replies(orderId: null, (phone, MemberReplies.NoOrderNumbered(number), null))
            : Replies(order.Id, (phone, MemberReplies.Status(order, business), null));
    }

    private Task<string> CustomerPhoneAsync(Order order, CancellationToken ct) =>
        db.Customers.Where(c => c.Id == order.CustomerId).Select(c => c.Phone).SingleAsync(ct);

    // A millisecond apart, so two of them to the same number, as to an owner who is also the cashier, keep their order.
    private List<OutboundMessage> Replies(Guid? orderId, params (string To, string Text, OutboundButton? Button)[] replies)
    {
        DateTimeOffset now = clock.GetUtcNow();
        return
        [
            .. replies.Select((reply, i) => new OutboundMessage(
                Guid.CreateVersion7(), reply.To, reply.Text, reply.Button is null ? null : [reply.Button], List: null, now.AddMilliseconds(i), orderId)),
        ];
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Order {OrderId} is ready for delivery, but the business has no active courier to take it")]
    private static partial void LogNoCourier(ILogger logger, Guid orderId);
}
