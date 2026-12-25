using Scalar.AspNetCore;

namespace Qinti.Api.Infrastructure.Http;

internal static class OpenApiConfiguration
{
    public static IServiceCollection AddApiDocumentation(this IServiceCollection services) =>
        services.AddOpenApi(options =>
        {
            options.AddOperationTransformer<ApiProblemTransformer>();
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Components?.Schemas?.Remove("ProblemDetails");
                return Task.CompletedTask;
            });
        });

    public static IEndpointRouteBuilder MapApiDocumentation(this IEndpointRouteBuilder app)
    {
        if (app.ServiceProvider.GetRequiredService<IHostEnvironment>().IsDevelopment())
        {
            app.MapOpenApi();
            app.MapScalarApiReference();
        }

        return app;
    }
}
