using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using OllamaSharp;

namespace Qinti.Api.Infrastructure.Models;

internal static class ModelsConfiguration
{
    private const string ModelHttpClient = "model";

    // Ollama today; Claude Haiku in January with the same configuration section (decision 7).
    public static IServiceCollection AddModels(this IServiceCollection services)
    {
        services.AddOptions<ModelOptions>().BindConfiguration(ModelOptions.Section).ValidateDataAnnotations().ValidateOnStart();

        // ModelClient sets the limit of each call; HttpClient's 100 seconds are too short for a model on a CPU.
        services.AddHttpClient(ModelHttpClient, (provider, http) =>
        {
            http.BaseAddress = provider.GetRequiredService<IOptions<ModelOptions>>().Value.Endpoint;
            http.Timeout = Timeout.InfiniteTimeSpan;
        });
        services.AddScoped<IChatClient>(provider => new OllamaApiClient(
            provider.GetRequiredService<IHttpClientFactory>().CreateClient(ModelHttpClient),
            provider.GetRequiredService<IOptions<ModelOptions>>().Value.Name));
        return services.AddScoped<ModelClient>();
    }
}
