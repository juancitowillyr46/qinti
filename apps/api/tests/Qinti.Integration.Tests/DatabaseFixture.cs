using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Qinti.Api.Infrastructure.Database;
using Qinti.Api.Infrastructure.Tenancy;
using Testcontainers.PostgreSql;

namespace Qinti.Integration.Tests;

// One container per run (docs/testing.md 5): the migrations as postgres, the local password of app_agent and the seed.
// One API for the run too, connected as app_agent like in production: RLS also limits its worker.
public sealed class DatabaseFixture : IAsyncLifetime
{
    private const string AgentPassword = "app_agent_test_password";

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder(TestImages.SupabasePostgres)
        .WithCommand("-D", "/etc/postgresql") // the image reads its configuration (listen_addresses) from there
        .WithUsername("supabase_admin") // the image creates its roles, postgres included, from this superuser
        .WithPassword("supabase_test_password")
        .Build();

    private ApiFactory? _api;

    private HttpClient? _apiClient;

    public HttpClient Api => _apiClient ??= (_api = CreateApi(Environments.Development)).CreateClient();

    // The tests of the collection run one at a time, so each one scripts the model for itself.
    public ScriptedChatClient Model { get; } = new();

    // What Qinti sends to WhatsApp: each test reads only what its own business sent.
    public WhatsAppStub WhatsApp { get; } = new();

    private string PostgresConnectionString =>
        new NpgsqlConnectionStringBuilder(_container.GetConnectionString()) { Username = "postgres", Host = "127.0.0.1" }.ConnectionString;

    private string AgentConnectionString =>
        new NpgsqlConnectionStringBuilder(PostgresConnectionString) { Username = "app_agent", Password = AgentPassword }.ConnectionString;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        await WaitUntilReadyAsync();
        await using (AppDbContext db = CreatePostgresContext(tenantId: null))
        {
            await db.Database.MigrateAsync();
        }

        await ExecuteAsPostgresAsync($"alter role app_agent password '{AgentPassword}'");
        await ExecuteAsPostgresAsync(await File.ReadAllTextAsync(RepoPaths.Repository("database", "seed", "seed_local.sql")));
    }

    public async Task DisposeAsync()
    {
        _apiClient?.Dispose();
        if (_api is not null)
        {
            await _api.DisposeAsync();
        }

        await _container.DisposeAsync();
    }

    public ApiFactory CreateApi(string environment) => new(AgentConnectionString, environment, Model, WhatsApp);

    public AppDbContext CreatePostgresContext(Guid? tenantId) => CreateContext(PostgresConnectionString, tenantId);

    public AppDbContext CreateAgentContext(Guid? tenantId) => CreateContext(AgentConnectionString, tenantId);

    private static AppDbContext CreateContext(string connectionString, Guid? tenantId)
    {
        var tenant = new TenantContext();
        if (tenantId is Guid id)
        {
            tenant.Set(id);
        }

        var options = new DbContextOptionsBuilder<AppDbContext>();
        options.UseAppDatabase(connectionString, tenant);
        return new AppDbContext(options.Options, tenant);
    }

    private async Task ExecuteAsPostgresAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(PostgresConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    // The image restarts Postgres while it boots: wait until Supabase's auth schema answers.
    private async Task WaitUntilReadyAsync()
    {
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                await ExecuteAsPostgresAsync("select count(*) from auth.users");
                return;
            }
            catch (Exception ex) when (attempt < 60 && ex is NpgsqlException or InvalidOperationException)
            {
                await Task.Delay(TimeSpan.FromSeconds(1));
            }
        }
    }
}

[CollectionDefinition(Name)]
public sealed class DatabaseTests : ICollectionFixture<DatabaseFixture>
{
    public const string Name = "database";
}
