using FluentValidation;
using Qinti.Api.Features.Simulator.ListChannels;
using Qinti.Api.Features.Simulator.ListMessages;
using Qinti.Api.Features.Simulator.SendMessage;
using Qinti.Api.Features.Simulator.StreamMessages;

namespace Qinti.Api.Features;

internal static class FeaturesConfiguration
{
    public static IServiceCollection AddFeatures(this IServiceCollection services) =>
        services.AddValidatorsFromAssembly(typeof(FeaturesConfiguration).Assembly, includeInternalTypes: true)
            .AddScoped<SendMessageHandler>()
            .AddScoped<ListMessagesHandler>()
            .AddScoped<StreamMessagesHandler>()
            .AddScoped<ListChannelsHandler>();

    public static IEndpointRouteBuilder MapFeatures(this IEndpointRouteBuilder app)
    {
        MapSimulator(app);
        return app;
    }

    // The simulator writes as any number: in production that would be a hole (docs/security.md 7).
    private static void MapSimulator(IEndpointRouteBuilder app)
    {
        if (!app.ServiceProvider.GetRequiredService<IHostEnvironment>().IsDevelopment())
        {
            return;
        }

        RouteGroupBuilder simulator = app.MapGroup("/api/v1/simulator").WithTags("Simulator");
        SendMessageEndpoint.Map(simulator);
        ListMessagesEndpoint.Map(simulator);
        StreamMessagesEndpoint.Map(simulator);
        ListChannelsEndpoint.Map(simulator);
    }
}
