using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Http.Json;
using Qinti.Api.Domain;

namespace Qinti.Api.Infrastructure.Http;

internal static class ApiConventionsExtensions
{
    private static readonly Dictionary<int, (string Code, string Title, string Detail)> DefaultsByStatus = new()
    {
        [StatusCodes.Status400BadRequest] = (ErrorCodes.ValidationError, "Petición inválida", "La petición no es válida."),
        [StatusCodes.Status404NotFound] = (ErrorCodes.ResourceNotFound, "No encontrado", "El recurso solicitado no existe."),
        [StatusCodes.Status405MethodNotAllowed] = (ErrorCodes.MethodNotAllowed, "Método no permitido", "El método HTTP no está permitido en esta ruta."),
        [StatusCodes.Status500InternalServerError] = (ErrorCodes.InternalError, "Error interno", "Ocurrió un error inesperado. Intente de nuevo más tarde."),
    };

    public static IServiceCollection AddApiConventions(this IServiceCollection services)
    {
        ValidatorOptions.Global.LanguageManager.Culture = new CultureInfo("es");

        services.ConfigureHttpJsonOptions(ConfigureJson);
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddProblemDetails(options => options.CustomizeProblemDetails = Customize);
        return services;
    }

    public static IApplicationBuilder UseApiConventions(this IApplicationBuilder app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        return app;
    }

    private static void ConfigureJson(JsonOptions options)
    {
        JsonSerializerOptions json = options.SerializerOptions;
        json.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        json.DictionaryKeyPolicy = JsonNamingPolicy.CamelCase;
        json.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
        json.NumberHandling = JsonNumberHandling.Strict;
        json.Converters.Add(new JsonStringEnumConverter(new UpperSnakeNamingPolicy(), allowIntegerValues: false));
    }

    private static void Customize(ProblemDetailsContext context)
    {
        Microsoft.AspNetCore.Mvc.ProblemDetails problem = context.ProblemDetails;
        int status = problem.Status ?? context.HttpContext.Response.StatusCode;
        problem.Status = status;

        if (!problem.Extensions.TryGetValue("code", out object? value) || value is not string code)
        {
            (code, problem.Title, problem.Detail) = DefaultsFor(status);
            problem.Extensions["code"] = code;
        }

        problem.Type = $"https://qinti/errors/{code.ToLowerInvariant().Replace('_', '-')}";
        problem.Extensions["traceId"] = Activity.Current?.TraceId.ToString() ?? context.HttpContext.TraceIdentifier;
    }

    private static (string Code, string Title, string Detail) DefaultsFor(int status) =>
        DefaultsByStatus.TryGetValue(status, out var defaults)
            ? defaults
            : DefaultsByStatus[status < StatusCodes.Status500InternalServerError ? StatusCodes.Status400BadRequest : StatusCodes.Status500InternalServerError];
}
