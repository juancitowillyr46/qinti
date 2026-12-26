using System.Net.Http.Headers;
using Microsoft.Extensions.Options;

namespace Qinti.Api.Infrastructure.Channels;

internal static class ChannelsConfiguration
{
    public const string WhatsAppHttpClient = "whatsapp";

    public static IServiceCollection AddChannels(this IServiceCollection services)
    {
        services.AddOptions<WhatsAppOptions>().BindConfiguration(WhatsAppOptions.Section).ValidateDataAnnotations().ValidateOnStart();

        // Meta documents the User-Agent as optional when downloading media; without one, some downloads fail.
        services.AddHttpClient(WhatsAppHttpClient, (provider, http) =>
        {
            http.BaseAddress = provider.GetRequiredService<IOptions<WhatsAppOptions>>().Value.GraphApi;
            http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Qinti", "0.1"));
        });
        return services.AddSingleton<SimulatorStreams>()
            .AddSingleton<IMessageChannel, SimulatorChannel>()
            .AddSingleton<IMessageChannel, WhatsAppChannel>()
            .AddSingleton<WhatsAppMedia>();
    }
}
