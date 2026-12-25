namespace Qinti.Api.Domain;

// Only the model reads them, as the result of a function, so their detail is in Spanish and tells it what to do.
public static class AgentErrors
{
    public const string DishNotFoundCode = "DISH_NOT_FOUND";
    public const string DishAmbiguousCode = "DISH_AMBIGUOUS";
    public const string ChoiceRequiredCode = "CHOICE_REQUIRED";
    public const string ChoiceNotOfferedCode = "CHOICE_NOT_OFFERED";
    public const string DishNotRequestedCode = "DISH_NOT_REQUESTED";
    public const string ItemNotInOrderCode = "ITEM_NOT_IN_ORDER";
    public const string DataNotGivenCode = "DATA_NOT_GIVEN";
    public const string InvalidArgumentsCode = "INVALID_ARGUMENTS";
    public const string UnknownFunctionCode = "UNKNOWN_FUNCTION";

    public static Error DishNotFound(string asked, string offers) =>
        Tool(DishNotFoundCode, "Plato no encontrado", $"Hoy no hay '{asked}'. Díselo al cliente y ofrécele lo que hay: {offers}.");

    public static Error DishAmbiguous(string asked, string dishes) =>
        Tool(DishAmbiguousCode, "Plato ambiguo", $"'{asked}' puede ser: {dishes}. Pregúntale al cliente cuál quiere.");

    public static Error ChoiceRequired(string offer, string label, string dishes) =>
        Tool(ChoiceRequiredCode, "Falta elegir", $"{offer} trae {label} a elegir: {dishes}. Pregúntale al cliente cuál quiere y nómbrale todas las opciones.");

    public static Error ChoiceNotOffered(string option, string offer, string label, string dishes) =>
        Tool(
            ChoiceNotOfferedCode,
            "No es una opción",
            $"'{option}' no es una opción de {label}. {offer} trae {label} a elegir: {dishes}. Usa en option la que pidió el cliente, o pregúntale cuál quiere.");

    public static Error DishNotRequested(string dish, string offers) =>
        Tool(
            DishNotRequestedCode,
            "Plato no pedido",
            $"El cliente no ha mencionado {dish}. Si pidió algo que no hay, díselo y ofrécele: {offers}. Si no, pregúntale qué quiere.");

    public static Error ItemNotInOrder(string item) =>
        Tool(ItemNotInOrderCode, "No está en el pedido", $"{item} no está en el pedido.");

    public static Error DataNotGiven(string unsaid) =>
        Tool(DataNotGivenCode, "Dato no dado", $"El cliente no dijo: {unsaid}. Guarda solo lo que escribió, con sus palabras, y pídele lo que falte.");

    public static Error ModalityNotGiven(string modality) =>
        Tool(DataNotGivenCode, "Dato no dado", $"El cliente no ha dicho que sea {modality}. Si no ha dicho cómo lo quiere, pregúntale si es a domicilio o para recoger.");

    public static Error InvalidArguments(string detail) => Tool(InvalidArgumentsCode, "Datos inválidos", detail);

    public static Error UnknownFunction(string name) => Tool(UnknownFunctionCode, "Función desconocida", $"La función '{name}' no existe.");

    private static Error Tool(string code, string title, string detail) => new(code, title, detail, StatusCodes.Status422UnprocessableEntity);
}
