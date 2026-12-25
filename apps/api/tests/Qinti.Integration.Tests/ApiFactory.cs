using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Integration.Tests;

public sealed class ApiFactory(string connectionString, string environment) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.UseEnvironment(environment);
        builder.UseSetting($"ConnectionStrings:{DatabaseConfiguration.ConnectionStringName}", connectionString);
    }
}
