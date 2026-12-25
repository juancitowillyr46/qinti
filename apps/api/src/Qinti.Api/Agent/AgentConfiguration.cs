namespace Qinti.Api.Agent;

internal static class AgentConfiguration
{
    public static IServiceCollection AddAgent(this IServiceCollection services) =>
        services.AddSingleton(TimeProvider.System)
            .AddSingleton<MessageWorker>()
            .AddHostedService(provider => provider.GetRequiredService<MessageWorker>())
            .AddSingleton<Inbox>()
            .AddScoped<MessageProcessor>();
}
