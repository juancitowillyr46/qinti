using Microsoft.EntityFrameworkCore;
using Qinti.Api.Domain;

namespace Qinti.Api.Infrastructure.Database;

internal sealed record TodaysOrder(int Number, OrderStatus Status, OrderModality Modality);

internal static class OrderQueries
{
    public static Task<List<TodaysOrder>> ListTodaysOrdersAsync(this IQueryable<Order> orders, Guid conversationId, DateOnly today, CancellationToken ct) =>
        orders.TodaysOrdersOf(conversationId, today)
            .OrderBy(o => o.Number)
            .Select(o => new TodaysOrder(o.Number, o.Status, o.Modality))
            .ToListAsync(ct);

    public static IQueryable<Order> LatestAwaitingPayment(this IQueryable<Order> orders, Guid conversationId, DateOnly today) =>
        orders.TodaysOrdersOf(conversationId, today).Where(o => o.Status == OrderStatus.PendingPayment).OrderByDescending(o => o.Number);

    // A customer only reaches the orders of their own conversation (docs/security.md 5).
    private static IQueryable<Order> TodaysOrdersOf(this IQueryable<Order> orders, Guid conversationId, DateOnly today) =>
        orders.Where(o => o.ConversationId == conversationId && o.ServiceDate == today);
}
