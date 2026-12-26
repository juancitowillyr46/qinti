using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Qinti.Integration.Tests;

[Collection(DatabaseTests.Name)]
public sealed class SimulatorTests(DatabaseFixture db)
{
    private const string Sofia = "+573000000101";

    // A double click in the simulator, or a retry from Meta (docs/testing.md 3).
    [Fact]
    public async Task The_same_external_id_twice_is_saved_and_answered_once()
    {
        TestBusiness business = await TestBusiness.CreateAsync(db);
        string externalId = $"sim-{Guid.NewGuid():N}";

        JsonElement[] accepted = await Task.WhenAll(
            db.Api.SendAsync(business.ChannelId, Sofia, "Buenas tardes", externalId),
            db.Api.SendAsync(business.ChannelId, Sofia, "Buenas tardes", externalId));

        Assert.Equal(accepted[0].GetProperty("messageId").GetString(), accepted[1].GetProperty("messageId").GetString());
        Assert.Equal(["IN Buenas tardes", $"OUT {business.Greeting}"], await db.Api.ChatWhenAnsweredAsync(business.ChannelId, Sofia));
    }

    // The simulator writes as any number: in production, or through the webhook's tunnel, which keeps its own address as
    // the host, that would be a hole (docs/security.md 7).
    [Theory]
    [InlineData("Production", "localhost")]
    [InlineData("Development", "qinti-tunnel.ngrok-free.dev")]
    public async Task Every_simulator_route_answers_404_in_production_and_through_the_tunnel(string environment, string host)
    {
        TestBusiness business = await TestBusiness.CreateAsync(db);
        string chat = $"channelId={business.ChannelId}&phone={Uri.EscapeDataString(Sofia)}";
        var message = new { channelId = business.ChannelId, from = Sofia, externalId = $"sim-{Guid.NewGuid():N}", type = "TEXT", text = "Buenas tardes" };
        (HttpMethod Method, string Path)[] routes =
        [
            (HttpMethod.Post, "/api/v1/simulator/messages"),
            (HttpMethod.Get, $"/api/v1/simulator/messages?{chat}"),
            (HttpMethod.Get, $"/api/v1/simulator/stream?{chat}"),
            (HttpMethod.Get, "/api/v1/simulator/channels"),
        ];

        await using ApiFactory api = db.CreateApi(environment);
        using HttpClient client = api.CreateClient();
        foreach ((HttpMethod method, string path) in routes)
        {
            using var request = new HttpRequestMessage(method, new Uri(path, UriKind.Relative));
            request.Headers.Host = host;
            request.Content = method == HttpMethod.Post ? JsonContent.Create(message) : null;
            using HttpResponseMessage response = await client.SendAsync(request);
            Assert.True(response.StatusCode == HttpStatusCode.NotFound, $"{method} {path} answered {response.StatusCode} in {environment} on {host}.");
        }
    }
}
