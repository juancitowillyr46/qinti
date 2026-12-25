using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Qinti.Api.Infrastructure.Http;

/// <summary>Error body (Problem Details, RFC 9457) as the API sends it.</summary>
/// <param name="Type">Error type URI.</param>
/// <param name="Title">Short title, in Spanish.</param>
/// <param name="Status">HTTP status code.</param>
/// <param name="Detail">What happened, in Spanish.</param>
/// <param name="Code">Error code in UPPER_SNAKE.</param>
/// <param name="TraceId">Identifier to find the request in the logs.</param>
/// <param name="Errors">Errors by field (camelCase path), only with VALIDATION_ERROR.</param>
public sealed record ApiProblem(
    string Type,
    string Title,
    int Status,
    string Detail,
    string Code,
    string TraceId,
    IReadOnlyDictionary<string, string[]>? Errors = null);

internal sealed class ApiProblemTransformer : IOpenApiOperationTransformer
{
    private const string ProblemContentType = "application/problem+json";
    private const string ProblemSchemaName = nameof(ApiProblem);

    public async Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        IOpenApiSchema schema = await ProblemSchemaAsync(context, cancellationToken);
        operation.Responses ??= [];
        operation.Responses["500"] = new OpenApiResponse
        {
            Description = "Error interno (INTERNAL_ERROR).",
            Content = new Dictionary<string, OpenApiMediaType> { [ProblemContentType] = new OpenApiMediaType() },
        };

        foreach (IOpenApiResponse response in operation.Responses.Values)
        {
            if (response.Content?.TryGetValue(ProblemContentType, out OpenApiMediaType? media) == true)
            {
                media.Schema = schema;
            }
        }
    }

    private static async Task<IOpenApiSchema> ProblemSchemaAsync(OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        OpenApiDocument document = context.Document!;
        document.Components ??= new OpenApiComponents();
        document.Components.Schemas ??= new Dictionary<string, IOpenApiSchema>();
        if (!document.Components.Schemas.ContainsKey(ProblemSchemaName))
        {
            document.Components.Schemas[ProblemSchemaName] =
                await context.GetOrCreateSchemaAsync(typeof(ApiProblem), cancellationToken: cancellationToken);
        }

        return new OpenApiSchemaReference(ProblemSchemaName, document);
    }
}
