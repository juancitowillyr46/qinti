using Microsoft.EntityFrameworkCore;
using Npgsql;
using Qinti.Api.Infrastructure.Tenancy;

namespace Qinti.Api.Infrastructure.Database;

public static class DatabaseConfiguration
{
    public const string ConnectionStringName = "Default";

    public static DbContextOptionsBuilder UseAppDatabase(this DbContextOptionsBuilder options, string connectionString, TenantContext tenantContext)
    {
        ArgumentNullException.ThrowIfNull(options);
        EnsureConnectionResetsOnClose(connectionString);
        return options
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(new TenantSaveChangesInterceptor(tenantContext), new RlsSessionInterceptor(tenantContext), new TimestampsInterceptor());
    }

    internal static IServiceCollection AddDatabase(this IServiceCollection services)
    {
        services.AddScoped<TenantContext>();
        services.AddDbContext<AppDbContext>((provider, options) => options.UseAppDatabase(
            GetRequiredConnectionString(provider.GetRequiredService<IConfiguration>()),
            provider.GetRequiredService<TenantContext>()));
        services.AddHostedService<ConnectionStringValidator>();
        services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database");
        return services;
    }

    private static string GetRequiredConnectionString(IConfiguration configuration)
    {
        string? connectionString = configuration.GetConnectionString(ConnectionStringName);
        return string.IsNullOrWhiteSpace(connectionString)
            ? throw new InvalidOperationException(
                $"Missing ConnectionStrings:{ConnectionStringName}. Set it with User Secrets or the ConnectionStrings__{ConnectionStringName} environment variable.")
            : connectionString;
    }

    // With No Reset On Close, a pooled connection would keep the business of the previous message if clearing it failed.
    private static void EnsureConnectionResetsOnClose(string connectionString)
    {
        if (new NpgsqlConnectionStringBuilder(connectionString).NoResetOnClose)
        {
            throw new InvalidOperationException(
                $"ConnectionStrings:{ConnectionStringName} cannot use 'No Reset On Close=true': the business of one message could reach the next.");
        }
    }

    private sealed class ConnectionStringValidator(IConfiguration configuration) : IHostedService
    {
        public Task StartAsync(CancellationToken cancellationToken)
        {
            EnsureConnectionResetsOnClose(GetRequiredConnectionString(configuration));
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
