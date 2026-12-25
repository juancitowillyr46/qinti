using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Integration.Tests;

public sealed class ApiFactory(string connectionString, string environment, IChatClient? model = null) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.UseEnvironment(environment);
        builder.UseSetting($"ConnectionStrings:{DatabaseConfiguration.ConnectionStringName}", connectionString);
        builder.ConfigureTestServices(services => services.AddSingleton(model ?? new ScriptedChatClient()));
    }
}
