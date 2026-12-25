namespace Qinti.Api.Domain;

public static class SimulatorErrors
{
    // A business's real WhatsApp answers like a channel that does not exist: the simulator must not reveal it.
    public static readonly Error ChannelNotFound =
        new(ErrorCodes.ResourceNotFound, "No encontrado", "El canal no existe o no es de prueba.", StatusCodes.Status404NotFound);
}
