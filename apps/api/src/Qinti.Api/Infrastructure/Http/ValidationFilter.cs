using FluentValidation;
using Qinti.Api.Domain;

namespace Qinti.Api.Infrastructure.Http;

internal static class ValidationFilter
{
    public static RouteHandlerBuilder WithValidation<TRequest>(this RouteHandlerBuilder builder)
        where TRequest : class =>
        builder.AddEndpointFilter(async (context, next) =>
        {
            TRequest? request = context.Arguments.OfType<TRequest>().FirstOrDefault();
            if (request is null)
            {
                return ValidationProblem(new Dictionary<string, string[]> { ["body"] = ["El cuerpo de la petición es obligatorio."] });
            }

            var validator = context.HttpContext.RequestServices.GetRequiredService<IValidator<TRequest>>();
            var validation = await validator.ValidateAsync(request, context.HttpContext.RequestAborted);
            if (validation.IsValid)
            {
                return await next(context);
            }

            return ValidationProblem(validation.Errors
                .GroupBy(failure => ToCamelPath(failure.PropertyName), StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.Select(failure => failure.ErrorMessage).ToArray(), StringComparer.Ordinal));
        });

    private static ProblemResult ValidationProblem(IReadOnlyDictionary<string, string[]> errors) =>
        new(StatusCodes.Status400BadRequest, ErrorCodes.ValidationError, "Datos inválidos", "Uno o más campos no son válidos.", errors);

    private static string ToCamelPath(string path) =>
        string.Join('.', path.Split('.').Select(segment => segment.Length == 0 ? segment : char.ToLowerInvariant(segment[0]) + segment[1..]));
}
