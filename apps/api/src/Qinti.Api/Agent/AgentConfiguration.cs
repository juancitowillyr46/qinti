namespace Qinti.Api.Agent;

internal static class AgentConfiguration
{
    public static IServiceCollection AddAgent(this IServiceCollection services)
    {
        services.AddOptions<AgentOptions>().BindConfiguration(AgentOptions.Section).ValidateDataAnnotations().ValidateOnStart();
        return services.AddSingleton(TimeProvider.System)
            .AddSingleton<MessageWorker>()
            .AddHostedService(provider => provider.GetRequiredService<MessageWorker>())
            .AddSingleton<Inbox>()
            .AddScoped<CustomerAgent>()
            .AddScoped<OrderDesk>()
            .AddScoped<MemberDesk>()
            .AddScoped<MessageProcessor>();
    }
}
