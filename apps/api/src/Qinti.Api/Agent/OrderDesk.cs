using Microsoft.EntityFrameworkCore;
using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Api.Agent;

internal abstract record OrderStep;

// A payment button of the summary.
internal sealed record ConfirmOrder(PaymentKind Payment) : OrderStep;

// An image: the receipt of a transfer, or one the agent cannot read.
internal sealed record TakeReceipt : OrderStep;

// "Cancele" with nothing in the draft: today's order, while the customer can still cancel it alone (decision 17).
internal sealed record CancelOrder : OrderStep;

// The steps that create or change an order. They run in the serializable transaction that saves the answer, once the
// customer is known, because two taps or two customers can cross over the number of the day, the dishes sold or the
// status (docs/conventions.md 2).
internal sealed class OrderDesk(AppDbContext db, TimeProvider clock)
{
    public async Task<CustomerTurn> RunAsync(OrderStep step, Conversation conversation, Message message, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(conversation);
        ArgumentNullException.ThrowIfNull(message);
        Business business = await db.Tenants.ReadBusinessAsync(ct);
        return step switch
        {
            ConfirmOrder confirm => await ConfirmAsync(confirm.Payment, conversation, message, business, ct),
            TakeReceipt => await TakeReceiptAsync(conversation, message, business, ct),
            CancelOrder => await CancelAsync(conversation, message, business, ct),
            _ => throw new ArgumentOutOfRangeException(nameof(step), step, null),
        };
    }

    // Only the last summary the customer saw is paid, and with a method the business still takes.
    private async Task<CustomerTurn> ConfirmAsync(PaymentKind payment, Conversation conversation, Message message, Business business, CancellationToken ct)
    {
        DateTimeOffset now = clock.GetUtcNow();
        DateOnly today = business.Today(now);
        var draft = OrderDraft.Read(conversation.Draft);
        if (draft.ShownSummary is null)
        {
            return Say(conversation, await StatusAsync(conversation, today, ct) ?? OrderReplies.NoOrder);
        }

        TodaysMenu? menu = await db.FindPublishedMenuAsync(today, ct);
        if (OrderReplies.IsClosed(menu, now, out string? closed))
        {
            return Say(conversation, closed);
        }

        var catalog = new MenuCatalog(menu);
        var priced = new PricedDraft(draft.OnMenu(catalog), catalog, business.DeliveryFee);
        PaymentMethod? method = await db.PaymentMethods.SingleOrDefaultAsync(p => p.Kind == payment && p.IsEnabled, ct);
        if (method is null || priced.Summary() != draft.ShownSummary)
        {
            return await ShowAgainAsync(conversation, priced, ct);
        }

        var order = priced.ToOrder(await NextNumberAsync(today, ct), today, conversation, payment);
        order.Place(message.Id, now);
        db.Orders.Add(order);
        await CountAsSoldAsync(order.Items, sign: 1, ct);
        return Say(conversation, OrderReplies.Placed(order, method), priced.Draft.WithoutOrder());
    }

    private async Task<CustomerTurn> TakeReceiptAsync(Conversation conversation, Message message, Business business, CancellationToken ct)
    {
        DateTimeOffset now = clock.GetUtcNow();
        DateOnly today = business.Today(now);
        Order? awaitingPayment = await db.Orders.LatestAwaitingPayment(conversation.Id, today).FirstOrDefaultAsync(ct);
        if (awaitingPayment is null)
        {
            return Say(conversation, await StatusAsync(conversation, today, ct) ?? OrderReplies.CannotSeeImages);
        }

        awaitingPayment.TakeReceipt(message.Id, message.Media!, now);
        return Say(conversation, OrderReplies.ReceiptTaken(awaitingPayment));
    }

    private async Task<CustomerTurn> CancelAsync(Conversation conversation, Message message, Business business, CancellationToken ct)
    {
        DateTimeOffset now = clock.GetUtcNow();
        DateOnly today = business.Today(now);
        Order? awaitingPayment = await db.Orders.LatestAwaitingPayment(conversation.Id, today).Include(o => o.Items).FirstOrDefaultAsync(ct);
        if (awaitingPayment is not null)
        {
            awaitingPayment.Cancel(message.Id, now);
            await CountAsSoldAsync(awaitingPayment.Items, sign: -1, ct);
            return Say(conversation, OrderReplies.Cancelled);
        }

        List<TodaysOrder> orders = await db.Orders.ListTodaysOrdersAsync(conversation.Id, today, ct);
        TodaysOrder? confirmed = orders.LastOrDefault(o => o.Status is OrderStatus.InPreparation or OrderStatus.Ready or OrderStatus.OutForDelivery);
        return Say(conversation, confirmed is null ? OrderReplies.NoOrder : OrderReplies.CannotCancel(confirmed));
    }

    // The order changed after the customer saw it, or the method is no longer taken: the customer sees it as it is now.
    private async Task<CustomerTurn> ShowAgainAsync(Conversation conversation, PricedDraft priced, CancellationToken ct)
    {
        if (priced.Summary() is not { } summary)
        {
            return Say(conversation, OrderReplies.Missing(priced.Draft.Missing()), priced.Draft);
        }

        List<PaymentKind> methods = await db.PaymentMethods.ListEnabledKindsAsync(ct);
        OutboundMessage shown = priced.SummaryMessage(conversation.Phone, methods, clock.GetUtcNow());
        return CustomerTurn.Say(shown, (priced.Draft with { ShownSummary = summary }).ToJson());
    }

    private async Task<int> NextNumberAsync(DateOnly today, CancellationToken ct)
    {
        OrderCounter counter = await db.OrderCounters.SingleOrDefaultAsync(c => c.ServiceDate == today, ct)
            ?? db.OrderCounters.Add(new OrderCounter { ServiceDate = today }).Entity;
        return counter.Next();
    }

    // What WhatsApp sold of each dish, against its optional quota (decision 15b).
    private async Task CountAsSoldAsync(IEnumerable<OrderItem> items, int sign, CancellationToken ct)
    {
        var sold = items.ToDictionary(item => item.OptionId, item => sign * item.Quantity);
        Guid[] optionIds = [.. sold.Keys];
        foreach (MenuOfferOption option in await db.MenuOfferOptions.Where(o => optionIds.Contains(o.Id)).ToListAsync(ct))
        {
            option.SoldCount += sold[option.Id];
        }
    }

    private async Task<string?> StatusAsync(Conversation conversation, DateOnly today, CancellationToken ct) =>
        OrderReplies.Status(await db.Orders.ListTodaysOrdersAsync(conversation.Id, today, ct));

    private CustomerTurn Say(Conversation conversation, string text, OrderDraft? draft = null) =>
        CustomerTurn.Say(OutboundMessage.TextOnly(conversation.Phone, text, clock.GetUtcNow()), draft?.ToJson());
}
