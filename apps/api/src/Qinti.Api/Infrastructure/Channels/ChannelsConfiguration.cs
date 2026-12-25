namespace Qinti.Api.Infrastructure.Channels;

internal static class ChannelsConfiguration
{
    public static IServiceCollection AddChannels(this IServiceCollection services) =>
        services.AddSingleton<SimulatorStreams>()
            .AddSingleton<IMessageChannel, SimulatorChannel>();
}
