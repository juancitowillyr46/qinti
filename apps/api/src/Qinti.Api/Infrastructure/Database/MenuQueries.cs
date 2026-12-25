using Microsoft.EntityFrameworkCore;
using Qinti.Api.Domain;

namespace Qinti.Api.Infrastructure.Database;

internal static class MenuQueries
{
    // Only what is published is sold (scenario 5). An option leaves the menu when it ran out or its quota for WhatsApp
    // is full (decision 15), and an offer when none of its options is left.
    public static async Task<TodaysMenu?> FindPublishedMenuAsync(this AppDbContext db, DateOnly serviceDate, CancellationToken ct)
    {
        TodaysMenu? menu = await db.DailyMenus
            .Where(m => m.ServiceDate == serviceDate && m.Status == DailyMenuStatus.Published)
            .Select(m => new TodaysMenu(
                m.OrdersUntil,
                m.Offers.OrderBy(o => o.SortOrder).Select(o => new Offer(
                    o.Name,
                    o.Description,
                    o.Price,
                    o.ChoiceLabel,
                    o.Options
                        .Where(x => x.SoldOutAt == null && (x.Quota == null || x.SoldCount < x.Quota) && x.Dish.IsActive)
                        .OrderBy(x => x.Dish.Name)
                        .Select(x => new OfferOption(x.Id, x.Dish.Name, x.Dish.Aliases, x.ExtraPrice))
                        .ToList()))
                .ToList()))
            .SingleOrDefaultAsync(ct);
        return menu is null ? null : menu with { Offers = [.. menu.Offers.Where(o => o.Options.Count > 0)] };
    }
}
