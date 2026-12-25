using Microsoft.EntityFrameworkCore;
using Qinti.Api.Domain;

namespace Qinti.Api.Infrastructure.Database;

internal sealed record TodaysOrder(int Number, OrderStatus Status, OrderModality Modality);

internal sealed record OrderProgress(
    Guid Id, int Number, OrderStatus Status, OrderModality Modality, PaymentKind Payment, string CustomerName, int Total, string? Courier, DateTimeOffset? DeliveredAt);

internal static class OrderQueries
{
    public static Task<List<TodaysOrder>> ListTodaysOrdersAsync(this IQueryable<Order> orders, Guid conversationId, DateOnly today, CancellationToken ct) =>
        orders.TodaysOrdersOf(conversationId, today)
            .OrderBy(o => o.Number)
            .Select(o => new TodaysOrder(o.Number, o.Status, o.Modality))
            .ToListAsync(ct);

    // The owner reaches any order of the day by its number, with the name of its courier.
    public static Task<OrderProgress?> FindTodaysOrderAsync(this AppDbContext db, DateOnly today, int number, CancellationToken ct) =>
        db.Orders
            .Where(o => o.ServiceDate == today && o.Number == number)
            .Select(o => new OrderProgress(
                o.Id,
                o.Number,
                o.Status,
                o.Modality,
                o.PaymentMethod,
                o.CustomerName,
                o.Total,
                db.TenantMembers.Where(m => m.Id == o.CourierMemberId).Select(m => m.DisplayName).FirstOrDefault(),
                o.DeliveredAt))
            .SingleOrDefaultAsync(ct);

    public static IQueryable<Order> LatestAwaitingPayment(this IQueryable<Order> orders, Guid conversationId, DateOnly today) =>
        orders.TodaysOrdersOf(conversationId, today).Where(o => o.Status == OrderStatus.PendingPayment).OrderByDescending(o => o.Number);

    // A customer only reaches the orders of their own conversation (docs/security.md 5).
    private static IQueryable<Order> TodaysOrdersOf(this IQueryable<Order> orders, Guid conversationId, DateOnly today) =>
        orders.Where(o => o.ConversationId == conversationId && o.ServiceDate == today);
}
