using System.Globalization;
using System.Text;
using Qinti.Api.Domain;

namespace Qinti.Api.Agent;

internal sealed record MenuChoice(Offer Offer, OfferOption Option)
{
    // The seco is part of what the customer and the cashier read: "Almuerzo del día con pollo guisado".
    public string Name => Offer.ChoiceLabel is null ? Offer.Name : NameOf(Offer.Name, Option.DishName);

    public int Price => Offer.Price;

    public int ExtraPrice => Option.ExtraPrice;

    public static string Lowercased(string dish) => string.Concat(dish[..1].ToLowerInvariant(), dish[1..]);

    // An order keeps only the names of the moment (docs/data-model.md 3): an offer named like its only dish says it once.
    public static string NameOf(string offer, string dish) => offer == dish ? offer : $"{offer} con {Lowercased(dish)}";
}

// Today's menu as the model reads it, and the way back from what the model wrote to an option of the menu.
// The code decides: a dish the menu does not have, or that the customer did not ask for, is never saved (decision 6).
internal sealed class MenuCatalog(TodaysMenu menu)
{
    // General names of the lunch in Colombia (docs/data-model.md 3).
    private static readonly Dictionary<string, string> Synonyms = new(StringComparer.Ordinal)
    {
        ["corrientazo"] = "almuerzo",
        ["bandeja"] = "almuerzo",
        ["ejecutivo"] = "almuerzo",
        ["menu"] = "almuerzo",
    };

    private static readonly HashSet<string> FillerWords = new(StringComparer.Ordinal)
    {
        "de", "del", "con", "la", "el", "lo", "los", "las", "un", "una", "uno", "al", "a", "y", "plato",
    };

    // Words that every lunch shares: saying them names no dish.
    private static readonly HashSet<string> GenericWords = new(StringComparer.Ordinal) { "almuerzo", "dia" };

    private IEnumerable<MenuChoice> Choices => menu.Offers.SelectMany(offer => offer.Options.Select(option => new MenuChoice(offer, option)));

    public Result<MenuChoice> Find(string offer, string? option)
    {
        ArgumentNullException.ThrowIfNull(offer);
        string asked = option is null ? offer : $"{offer} {option}";
        if (NamedIn(asked) is { Count: > 0 } named)
        {
            return named.Count == 1 ? named[0] : AgentErrors.DishAmbiguous(asked, Names(named));
        }

        Offer[] offers = OffersNamed(Key(offer));
        if (offers.Length > 1)
        {
            return AgentErrors.DishAmbiguous(offer, string.Join(", ", offers.Select(o => o.Name)));
        }

        if (offers.Length == 0)
        {
            return OneOf(Choices, option ?? offer, AgentErrors.DishNotFound(asked, OfferNames()));
        }

        Offer found = offers[0];
        IEnumerable<MenuChoice> choices = found.Options.Select(o => new MenuChoice(found, o));
        if (option is not null)
        {
            return OneOf(choices, option, found.ChoiceLabel is { } label
                ? AgentErrors.ChoiceNotOffered(option, found.Name, Lowercased(label), Dishes(found))
                : AgentErrors.DishNotFound(asked, OfferNames()));
        }

        return found.Options.Count == 1 ? new MenuChoice(found, found.Options[0]) : ChoiceRequired(found);
    }

    public static Error ChoiceRequired(Offer offer)
    {
        ArgumentNullException.ThrowIfNull(offer);
        return AgentErrors.ChoiceRequired(offer.Name, Lowercased(offer.ChoiceLabel ?? "plato"), Dishes(offer));
    }

    public MenuChoice? FindOption(Guid optionId) => Choices.FirstOrDefault(choice => choice.Option.Id == optionId);

    // A dish the model saves must be one the customer or the agent's last reply named.
    public static bool IsMentioned(MenuChoice choice, string spoken)
    {
        ArgumentNullException.ThrowIfNull(choice);
        string[] said = Spanish.Words(spoken);
        return NamesOf(choice.Option).SelectMany(words => words).Where(word => !GenericWords.Contains(word))
            .Any(word => said.Any(other => Spanish.IsSimilar(word, other)));
    }

    public string OfferNames() => string.Join(", ", menu.Offers.Select(offer => offer.Name));

    public IEnumerable<int> Prices() =>
        menu.Offers.SelectMany(offer => offer.Options.SelectMany(option => new[] { offer.Price, option.ExtraPrice, offer.Price + option.ExtraPrice }));

    public string ToPrompt() => string.Join('\n', menu.Offers.Select(OfferLine));

    private static string OfferLine(Offer offer)
    {
        StringBuilder line = new StringBuilder().Append(CultureInfo.InvariantCulture, $"- {offer.Name}: {offer.Price}");
        if (offer.Description is { } description)
        {
            line.Append(CultureInfo.InvariantCulture, $". {description.TrimEnd('.')}");
        }

        if (offer.ChoiceLabel is { } label)
        {
            line.Append(CultureInfo.InvariantCulture, $". {label} a elegir: ");
            line.AppendJoin(", ", offer.Options.Select(o => o.ExtraPrice == 0 ? Lowercased(o.DishName) : $"{Lowercased(o.DishName)} (+{o.ExtraPrice})"));
        }

        return line.Append('.').ToString();
    }

    // The dishes whose whole name or alias was written. A name inside a longer one does not count: "pollo a la plancha"
    // is not also "pollo".
    public IReadOnlyList<MenuChoice> NamedIn(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        HashSet<string> asked = Key(text);
        (MenuChoice Choice, HashSet<string> Name)[] named =
        [
            .. Choices
                .Select(choice => (Choice: choice, Name: NamesOf(choice.Option).Where(name => name.Count > 0 && name.IsSubsetOf(asked)).MaxBy(name => name.Count)))
                .Where(match => match.Name is not null)
                .Select(match => (match.Choice, match.Name!)),
        ];
        return [.. named.Where(match => !named.Any(other => other.Name.IsProperSupersetOf(match.Name))).Select(match => match.Choice)];
    }

    private Offer[] OffersNamed(HashSet<string> asked)
    {
        if (asked.Count == 0)
        {
            return [];
        }

        Offer[] exact = [.. menu.Offers.Where(offer => Key(offer.Name).SetEquals(asked))];
        return exact.Length > 0 ? exact : [.. menu.Offers.Where(offer => asked.IsSubsetOf(Key(offer.Name)))];
    }

    // Part of a dish's name, like "pollo": one dish if only one has it, a question if several do.
    private static Result<MenuChoice> OneOf(IEnumerable<MenuChoice> choices, string asked, Error notFound)
    {
        HashSet<string> words = Key(asked);
        MenuChoice[] fitting = words.Count == 0 ? [] : [.. choices.Where(choice => NamesOf(choice.Option).Any(words.IsSubsetOf))];
        return fitting.Length switch
        {
            1 => fitting[0],
            > 1 => AgentErrors.DishAmbiguous(asked, Names(fitting)),
            _ => notFound,
        };
    }

    private static IEnumerable<HashSet<string>> NamesOf(OfferOption option) => [Key(option.DishName), .. option.Aliases.Select(Key)];

    private static HashSet<string> Key(string text)
    {
        HashSet<string> words = [.. Spanish.Words(text).Select(word => Synonyms.GetValueOrDefault(word, word))];
        words.RemoveWhere(word => FillerWords.Contains(word) || word.All(char.IsAsciiDigit));
        return words;
    }

    private static string Names(IEnumerable<MenuChoice> choices) => Spanish.Or([.. choices.Select(choice => choice.Name)]);

    private static string Dishes(Offer offer) => Spanish.Or([.. offer.Options.Select(option => Lowercased(option.DishName))]);

    private static string Lowercased(string text) => MenuChoice.Lowercased(text);
}
