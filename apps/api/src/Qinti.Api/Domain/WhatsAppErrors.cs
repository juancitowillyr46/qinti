namespace Qinti.Api.Domain;

public static class WhatsAppErrors
{
    public static readonly Error InvalidSignature =
        new(ErrorCodes.InvalidSignature, "Firma inválida", "La firma del webhook no es válida.", StatusCodes.Status401Unauthorized);

    public static readonly Error InvalidVerifyToken =
        new(ErrorCodes.InvalidVerifyToken, "Token inválido", "El token de verificación del webhook no coincide.", StatusCodes.Status403Forbidden);

    public static readonly Error InvalidNotification =
        new(ErrorCodes.ValidationError, "Petición inválida", "El cuerpo no es una notificación de WhatsApp.", StatusCodes.Status400BadRequest);
}
