namespace Qinti.Api.Domain;

// The published menu of the day with only what can still be sold: what the agent offers (decision 15).
public sealed record TodaysMenu(DateTimeOffset OrdersUntil, IReadOnlyList<Offer> Offers);

public sealed record Offer(string Name, string? Description, int Price, string? ChoiceLabel, IReadOnlyList<OfferOption> Options);

public sealed record OfferOption(Guid Id, string DishName, IReadOnlyList<string> Aliases, int ExtraPrice);
