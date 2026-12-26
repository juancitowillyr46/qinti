using FluentValidation;
using Qinti.Api.Features.Simulator.ListChannels;
using Qinti.Api.Features.Simulator.ListMessages;
using Qinti.Api.Features.Simulator.SendMessage;
using Qinti.Api.Features.Simulator.StreamMessages;
using Qinti.Api.Features.WhatsApp.ReceiveMessages;
using Qinti.Api.Features.WhatsApp.VerifyWebhook;

namespace Qinti.Api.Features;

internal static class FeaturesConfiguration
{
    public static IServiceCollection AddFeatures(this IServiceCollection services) =>
        services.AddValidatorsFromAssembly(typeof(FeaturesConfiguration).Assembly, includeInternalTypes: true)
            .AddScoped<SendMessageHandler>()
            .AddScoped<ListMessagesHandler>()
            .AddScoped<StreamMessagesHandler>()
            .AddScoped<ListChannelsHandler>()
            .AddScoped<VerifyWebhookHandler>()
            .AddScoped<ReceiveMessagesHandler>();

    public static IEndpointRouteBuilder MapFeatures(this IEndpointRouteBuilder app)
    {
        MapWhatsAppWebhook(app);
        MapSimulator(app);
        return app;
    }

    private static void MapWhatsAppWebhook(IEndpointRouteBuilder app)
    {
        RouteGroupBuilder webhook = app.MapGroup("/api/v1/webhooks/whatsapp").WithTags("WhatsApp");
        VerifyWebhookEndpoint.Map(webhook);
        ReceiveMessagesEndpoint.Map(webhook);
    }

    // The simulator writes as any number: in production that would be a hole, and so would it through the webhook's
    // tunnel, which reaches the API with its own address as the host (docs/security.md 7).
    private static void MapSimulator(IEndpointRouteBuilder app)
    {
        if (!app.ServiceProvider.GetRequiredService<IHostEnvironment>().IsDevelopment())
        {
            return;
        }

        RouteGroupBuilder simulator = app.MapGroup("/api/v1/simulator").WithTags("Simulator").RequireHost("localhost");
        SendMessageEndpoint.Map(simulator);
        ListMessagesEndpoint.Map(simulator);
        StreamMessagesEndpoint.Map(simulator);
        ListChannelsEndpoint.Map(simulator);
    }
}
