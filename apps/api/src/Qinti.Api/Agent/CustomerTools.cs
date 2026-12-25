using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.AI;
using Qinti.Api.Domain;

namespace Qinti.Api.Agent;

internal sealed record ToolOutcome(string Text, bool IsError = false);

// What the model and the functions share while one message is answered.
internal sealed class CustomerTurnState(MenuCatalog menu, int deliveryFee, OrderDraft draft, string customerSaid, string? lastReply)
{
    public MenuCatalog Menu { get; } = menu;

    // The draft as the message found it; the functions change Draft.
    public OrderDraft Before { get; } = draft;

    public OrderDraft Draft { get; set; } = draft;

    public string CustomerSaid { get; } = customerSaid;

    public string Spoken => $"{CustomerSaid} {lastReply}";

    public PricedDraft Priced() => new(Draft, Menu, deliveryFee);
}

// The functions of the customer role (docs/security.md 5). They only change the draft of the conversation, and none
// takes the id of a business, a customer, a phone or a recipient. The model proposes; they check everything.
internal static class CustomerTools
{
    public const string SetItemName = "set_item";
    public const string SetModalityName = "set_modality";
    public const string SetCustomerName = "set_customer";

    private const int MaxNotesLength = 100;
    private const int MaxNameLength = 60;
    private const int MaxAddressLength = 150;

    public static IList<AITool> Declarations { get; } =
    [
        Declare(SetItemName, "Agrega, cambia o quita un plato del pedido. Una llamada por plato.", """
            {"type":"object","properties":{
              "offer":{"type":"string","description":"Plato del menú que pidió el cliente, como almuerzo o churrasco"},
              "option":{"type":"string","description":"Lo que eligió dentro del plato, como el seco del almuerzo"},
              "quantity":{"type":"integer","description":"Cantidad final; 0 lo quita"},
              "notes":{"type":"string","description":"Petición especial, como sin ensalada"}},
             "required":["offer","quantity"]}
            """),
        Declare(SetModalityName, "Guarda si el pedido es a domicilio o para recoger en el local.", """
            {"type":"object","properties":{"modality":{"type":"string","enum":["domicilio","recoger"]}},"required":["modality"]}
            """),
        Declare(SetCustomerName, "Guarda el nombre y la dirección de entrega que dio el cliente.", """
            {"type":"object","properties":{"name":{"type":"string"},"address":{"type":"string"}},"required":[]}
            """),
    ];

    public static ToolOutcome Run(FunctionCallContent call, CustomerTurnState turn)
    {
        ArgumentNullException.ThrowIfNull(call);
        ArgumentNullException.ThrowIfNull(turn);
        return call.Name switch
        {
            SetItemName => SetItem(call, turn),
            SetModalityName => SetModality(call, turn),
            SetCustomerName => SetCustomer(call, turn),
            _ => Failed(AgentErrors.UnknownFunction(call.Name)),
        };
    }

    private static ToolOutcome SetItem(FunctionCallContent call, CustomerTurnState turn)
    {
        if (Text(call, "offer") is not { } offer)
        {
            return Failed(AgentErrors.InvalidArguments("Falta offer."));
        }

        if (!int.TryParse(Text(call, "quantity"), NumberStyles.None, CultureInfo.InvariantCulture, out int quantity) || quantity > OrderPricing.MaxQuantity)
        {
            return Failed(AgentErrors.InvalidArguments($"quantity debe ser un entero entre 0 y {OrderPricing.MaxQuantity}."));
        }

        string? notes = Text(call, "notes");
        if (notes?.Length > MaxNotesLength)
        {
            return Failed(AgentErrors.InvalidArguments($"notes debe tener hasta {MaxNotesLength} caracteres."));
        }

        Result<MenuChoice> found = turn.Menu.Find(offer, Text(call, "option"));
        if (!found.IsSuccess)
        {
            return Failed(found.Error);
        }

        MenuChoice choice = found.Value;
        bool inOrder = turn.Draft.QuantityOf(choice.Option.Id) > 0;
        if (quantity == 0 && !inOrder)
        {
            return Failed(AgentErrors.ItemNotInOrder(choice.Name));
        }

        // A seco nobody named is the model choosing for the customer: it has to ask, naming them all.
        if (quantity > 0 && !inOrder && !MenuCatalog.IsMentioned(choice, turn.Spoken))
        {
            return Failed(choice.Offer.ChoiceLabel is null
                ? AgentErrors.DishNotRequested(choice.Name, turn.Menu.OfferNames())
                : MenuCatalog.ChoiceRequired(choice.Offer));
        }

        // Small models add a request nobody made, like the "sin ensalada" of the prompt (apps/api/evals): the dish goes without it.
        string? unsaid = notes is not null && !Spanish.IsSaid(notes, turn.CustomerSaid) ? notes : null;
        string? kept = unsaid is null ? notes : null;
        turn.Draft = turn.Draft.WithItem(choice.Option.Id, quantity, kept);
        string done = quantity == 0 ? $"Quitado: {choice.Name}." : $"Guardado: {quantity} x {choice.Name}{(kept is null ? "" : $" ({kept})")}.";
        return Saved(turn, unsaid is null ? done : $"{done} La nota «{unsaid}» no se guardó: el cliente no la pidió.");
    }

    private static ToolOutcome SetModality(FunctionCallContent call, CustomerTurnState turn)
    {
        string[] said = Spanish.Words(Text(call, "modality") ?? "");
        OrderModality? modality = said.Contains("domicilio") ? OrderModality.Delivery : said.Contains("recoger") ? OrderModality.Pickup : null;
        if (modality is null)
        {
            return Failed(AgentErrors.InvalidArguments("modality debe ser domicilio o recoger."));
        }

        // The model picks one when the customer has not said it.
        if (!Spanish.Says(modality.Value, turn.CustomerSaid))
        {
            return Failed(AgentErrors.ModalityNotGiven(Describe(modality.Value)));
        }

        turn.Draft = turn.Draft with { Modality = modality };
        return Saved(turn, $"Guardado: {Describe(modality.Value)}.");
    }

    private static ToolOutcome SetCustomer(FunctionCallContent call, CustomerTurnState turn)
    {
        string? name = Text(call, "name");
        string? address = Text(call, "address");
        if (name is null && address is null)
        {
            return Failed(AgentErrors.InvalidArguments("No hay datos nuevos del cliente."));
        }

        if (name?.Length > MaxNameLength || address?.Length > MaxAddressLength)
        {
            return Failed(AgentErrors.InvalidArguments($"El nombre tiene hasta {MaxNameLength} caracteres y la dirección hasta {MaxAddressLength}."));
        }

        // The model makes up a whole customer when it has none, or writes "para recoger en el local" as the address: only
        // what the customer wrote is kept.
        string[] unsaid = [.. new[] { name, address }.OfType<string>().Where(value => !Spanish.IsSaid(value, turn.CustomerSaid))];
        string? keptName = unsaid.Contains(name) ? null : name;
        string? keptAddress = unsaid.Contains(address) ? null : address;
        if (keptName is null && keptAddress is null)
        {
            return Failed(AgentErrors.DataNotGiven(string.Join("; ", unsaid)));
        }

        turn.Draft = turn.Draft with { Name = keptName ?? turn.Draft.Name, Address = keptAddress ?? turn.Draft.Address };
        return Saved(turn, unsaid.Length == 0 ? "Datos guardados." : $"Datos guardados, sin lo que el cliente no dijo: {string.Join("; ", unsaid)}.");
    }

    // Small models reply without calling the functions for what the customer just asked: a dish, the modality, or taking
    // out or changing a dish (apps/api/evals).
    public static IReadOnlyList<string> Unsaved(string message, CustomerTurnState turn, IReadOnlyList<ToolCallRecord> calls)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(turn);
        ArgumentNullException.ThrowIfNull(calls);
        if (message.Contains('?', StringComparison.Ordinal))
        {
            return [];
        }

        IReadOnlyList<MenuChoice> named = turn.Menu.NamedIn(message);
        if (Spanish.TakesOut(message))
        {
            return [.. named.Where(choice => Stayed(turn, choice)).Select(choice => $"quitar {choice.Name}")];
        }

        if (Spanish.Refuses(message))
        {
            return [];
        }

        // After a failed set_item the model may be asking which dish the customer means, and that question is right.
        List<string> unsaved = calls.Any(call => call is { ToolName: SetItemName, IsError: true })
            ? []
            : [.. named.Where(choice => turn.Draft.QuantityOf(choice.Option.Id) == 0).Select(Asked)];
        if (Spanish.Swaps(message) && AddedBesideTheOthers(turn) is { } added)
        {
            unsaved.Add($"cambiar un plato por {added.Name}");
        }

        OrderModality[] said = [.. Enum.GetValues<OrderModality>().Where(modality => Spanish.Says(modality, message))];
        if (calls.All(call => call.ToolName != SetModalityName) && said is [var modality] && turn.Draft.Modality != modality)
        {
            unsaved.Add(Describe(modality));
        }

        return unsaved;
    }

    // qwen2.5 asks for a seco that the churrasco does not have (apps/api/evals).
    private static string Asked(MenuChoice choice) => choice.Offer.ChoiceLabel is null ? $"{choice.Name} (no trae nada a elegir)" : choice.Name;

    // A dish the order had when the message came and still has as many of.
    private static bool Stayed(CustomerTurnState turn, MenuChoice choice)
    {
        int had = turn.Before.QuantityOf(choice.Option.Id);
        return had > 0 && turn.Draft.QuantityOf(choice.Option.Id) >= had;
    }

    // "Cámbielo por carne asada" answered with the new dish next to the old one: something came in and nothing went out.
    private static MenuChoice? AddedBesideTheOthers(CustomerTurnState turn) =>
        turn.Before.Items.Count > 0 && turn.Before.Items.All(item => turn.Draft.QuantityOf(item.OptionId) >= item.Quantity)
            ? turn.Draft.Items.Where(item => turn.Before.QuantityOf(item.OptionId) == 0).Select(item => turn.Menu.FindOption(item.OptionId)).FirstOrDefault()
            : null;

    private static string Describe(OrderModality modality) => modality == OrderModality.Delivery ? "a domicilio" : "para recoger en el local";

    private static ToolOutcome Saved(CustomerTurnState turn, string done) => new($"{done} {turn.Priced().State()}");

    private static ToolOutcome Failed(Error error) => new($"Error, no se hizo nada. {error.Code}: {error.Detail}", IsError: true);

    private static string? Text(FunctionCallContent call, string name) =>
        call.Arguments?.TryGetValue(name, out object? value) == true && Plain(value)?.Trim() is { Length: > 0 } text ? text : null;

    // The model sometimes copies the schema and puts the value in it: {"type":"string","description":"sin ensalada"}.
    private static string? Plain(object? value) => value switch
    {
        JsonElement { ValueKind: JsonValueKind.Object } copied =>
            copied.TryGetProperty("description", out JsonElement inner) && inner.ValueKind == JsonValueKind.String ? inner.GetString() : null,
        JsonElement { ValueKind: JsonValueKind.Array or JsonValueKind.Null } => null,
        _ => Convert.ToString(value, CultureInfo.InvariantCulture),
    };

    private static AIFunctionDeclaration Declare(string name, string description, string schema) =>
        AIFunctionFactory.CreateDeclaration(name, description, JsonSerializer.Deserialize<JsonElement>(schema));
}
