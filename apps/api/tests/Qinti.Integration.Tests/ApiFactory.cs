using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Integration.Tests;

public sealed class ApiFactory(string connectionString, string environment, IChatClient? model = null, WhatsAppStub? whatsApp = null)
    : WebApplicationFactory<Program>
{
    // The Meta app of the tests: the webhook checks this secret, and the WhatsApp channel of every test business sends
    // with this token.
    public const string WhatsAppAppSecret = "test-app-secret";
    public const string WhatsAppAccessToken = "test-access-token";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.UseEnvironment(environment);
        builder.UseSetting($"ConnectionStrings:{DatabaseConfiguration.ConnectionStringName}", connectionString);
        builder.UseSetting("WhatsApp:AppSecret", WhatsAppAppSecret);
        builder.UseSetting($"WhatsApp:AccessTokens:{TestBusiness.AccessTokenRef}", WhatsAppAccessToken);
        // Every message is answered at once: no test waits for a customer to stop writing.
        builder.UseSetting("Agent:WaitForMoreSeconds", "0");
        // A send that fails on the way is tried again at once: no test waits for the next attempt.
        builder.UseSetting("WhatsApp:FirstRetryDelay", "00:00:00");
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton(model ?? new ScriptedChatClient());
            services.ConfigureHttpClientDefaults(http => http.ConfigurePrimaryHttpMessageHandler(() => whatsApp ?? new WhatsAppStub()));
        });
    }
}
