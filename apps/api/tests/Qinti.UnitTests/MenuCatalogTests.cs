using Qinti.Api.Agent;
using Qinti.Api.Domain;

namespace Qinti.UnitTests;

public sealed class MenuCatalogTests
{
    private static readonly MenuCatalog Catalog = new(new TodaysMenu(
        OrdersUntil: DateTimeOffset.MaxValue,
        Offers:
        [
            new Offer("Almuerzo del día", "Sopa de ajiaco, arroz, ensalada y jugo", 14000, "Seco",
            [
                Option("Pollo guisado", "guiso de pollo"),
                Option("Pollo a la plancha"),
                Option("Carne asada", "carne"),
                Option("Pescado frito", "pescado"),
            ]),
            new Offer("Churrasco", null, 28000, null, [Option("Churrasco")]),
        ]));

    // docs/testing.md 2: the code turns what the model wrote into a dish of today's menu, or says why it can't.
    [Theory]
    [InlineData("Almuerzo del día", "pollo guisado", "Almuerzo del día con pollo guisado")]
    [InlineData("almuerzo", "guiso de pollo", "Almuerzo del día con pollo guisado")]
    [InlineData("corrientazo", "carne", "Almuerzo del día con carne asada")]
    [InlineData("pescado frito", null, "Almuerzo del día con pescado frito")]
    [InlineData("churrasco", null, "Churrasco")]
    [InlineData("almuerzo", "pollo", AgentErrors.DishAmbiguousCode)]
    [InlineData("almuerzo", null, AgentErrors.ChoiceRequiredCode)]
    [InlineData("almuerzo", "sopa de ajiaco", AgentErrors.ChoiceNotOfferedCode)]
    [InlineData("lasaña", null, AgentErrors.DishNotFoundCode)]
    public void Finds_a_dish_by_its_name_or_an_alias_and_asks_when_several_fit(string offer, string? option, string expected)
    {
        Result<MenuChoice> found = Catalog.Find(offer, option);

        Assert.Equal(expected, found.IsSuccess ? found.Value.Name : found.Error.Code);
    }

    private static OfferOption Option(string dish, params string[] aliases) => new(Guid.CreateVersion7(), dish, aliases, ExtraPrice: 0);
}
