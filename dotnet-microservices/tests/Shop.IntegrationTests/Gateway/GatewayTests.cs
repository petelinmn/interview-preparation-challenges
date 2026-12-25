using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Routing;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Shop.Gateway;
using Shop.IntegrationTests.Infrastructure;
using Xunit;

namespace Shop.IntegrationTests.Gateway;

/// <summary>Фальшивый downstream: настоящий Kestrel на свободном порту, который возвращает всё, что получил.</summary>
public sealed class FakeDownstream : IAsyncDisposable
{
    private readonly WebApplication _app;
    public string Address { get; }
    public int Calls;

    private FakeDownstream(WebApplication app, string address)
    {
        _app = app;
        Address = address;
    }

    public static async Task<FakeDownstream> StartAsync(string name)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration.Sources.Clear();   // иначе подтянутся appsettings.json шлюза (Kestrel на порту 5000)
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["urls"] = "http://127.0.0.1:0" });
        builder.Logging.ClearProviders();
        var app = builder.Build();
        FakeDownstream? self = null;
        app.Map("/{**path}", (HttpContext http) =>
        {
            Interlocked.Increment(ref self!.Calls);
            return Results.Json(new
            {
                service = name, method = http.Request.Method, path = http.Request.Path.Value, query = http.Request.QueryString.Value,
                authorization = http.Request.Headers.Authorization.ToString(), requestId = http.Request.Headers["X-Request-Id"].ToString(),
            });
        });
        await app.StartAsync();
        self = new FakeDownstream(app, app.Urls.First());
        return self;
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();
}

public sealed class GatewayFixture : IAsyncLifetime
{
    public Dictionary<string, FakeDownstream> Services { get; } = new();
    public WebApplicationFactory<GatewayApi> Gateway { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        foreach (var s in new[] { "identity", "catalog", "basket", "ordering", "search" })
            Services[s] = await FakeDownstream.StartAsync(s);
        Gateway = Create(perMinute: 1000, authPerMinute: 1000);
    }

    public WebApplicationFactory<GatewayApi> Create(int perMinute, int authPerMinute) =>
        new WebApplicationFactory<GatewayApi>().WithWebHostBuilder(b =>
        {
            b.UseSetting("Otlp:Endpoint", "");
            b.UseSetting("Gateway:RateLimit:PerMinute", perMinute.ToString());
            b.UseSetting("Gateway:RateLimit:AuthPerMinute", authPerMinute.ToString());
            foreach (var (name, svc) in Services)
                b.UseSetting($"ReverseProxy:Clusters:{name}:Destinations:d1:Address", svc.Address);
        });

    public async Task DisposeAsync()
    {
        await Gateway.DisposeAsync();
        foreach (var s in Services.Values)
            await s.DisposeAsync();
    }
}

public class GatewayTests(GatewayFixture f) : IClassFixture<GatewayFixture>
{
    private static async Task<JsonElement> Json(HttpResponseMessage r) => JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement;

    [Theory]
    [InlineData("/api/auth/login", "identity", "/auth/login")]
    [InlineData("/api/products/42", "catalog", "/products/42")]
    [InlineData("/api/search/products?q=чай", "search", "/search/products")]
    public async Task PublicRoutes_AreForwardedToTheRightService_WithPrefixRemoved(string url, string service, string path)
    {
        var response = await f.Gateway.CreateClient().GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await Json(response);
        Assert.Equal(service, body.GetProperty("service").GetString());
        Assert.Equal(path, body.GetProperty("path").GetString());
    }

    [Fact]
    public async Task QueryString_AndMethod_ArePreserved()
    {
        var response = await f.Gateway.CreateClient().PostAsync("/api/products?x=1&y=два", new StringContent("{}"));
        var body = await Json(response);
        Assert.Equal("POST", body.GetProperty("method").GetString());
        Assert.Contains("x=1", body.GetProperty("query").GetString());
    }

    [Theory]
    [InlineData("/api/basket")]
    [InlineData("/api/orders")]
    public async Task ProtectedRoutes_WithoutToken_Are401_AndNeverReachDownstream(string url)
    {
        var before = f.Services.Values.Sum(s => s.Calls);

        var response = await f.Gateway.CreateClient().GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(before, f.Services.Values.Sum(s => s.Calls));
    }

    [Fact]
    public async Task ProtectedRoute_WithValidToken_PassesAuthorizationHeaderDownstream()
    {
        var token = TestTokens.User();
        var response = await f.Gateway.CreateClient().WithToken(token).GetAsync("/api/orders/abc");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await Json(response);
        Assert.Equal("ordering", body.GetProperty("service").GetString());
        Assert.Equal("/orders/abc", body.GetProperty("path").GetString());
        Assert.Equal("Bearer " + token, body.GetProperty("authorization").GetString());   // downstream проверит токен сам (defence in depth)
    }

    [Fact]
    public async Task ForgedOrGarbageToken_Is401()
    {
        var forged = TestTokens.User()[..^6] + "AAAAAA";   // подпись испорчена
        Assert.Equal(HttpStatusCode.Unauthorized, (await f.Gateway.CreateClient().WithToken(forged).GetAsync("/api/basket")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await f.Gateway.CreateClient().WithToken("not-a-jwt").GetAsync("/api/basket")).StatusCode);
    }

    [Fact]
    public async Task UnknownRoute_Is404() =>
        Assert.Equal(HttpStatusCode.NotFound, (await f.Gateway.CreateClient().GetAsync("/api/unknown")).StatusCode);

    [Fact]
    public async Task RequestId_IsGenerated_Forwarded_AndReturned()
    {
        var generated = await f.Gateway.CreateClient().GetAsync("/api/products");
        var id = generated.Headers.GetValues("X-Request-Id").Single();
        Assert.Equal(id, (await Json(generated)).GetProperty("requestId").GetString());

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/products");
        request.Headers.Add("X-Request-Id", "my-id-1");
        var echoed = await f.Gateway.CreateClient().SendAsync(request);
        Assert.Equal("my-id-1", echoed.Headers.GetValues("X-Request-Id").Single());
    }

    [Fact]
    public async Task AuthRoute_HasStricterRateLimit_ThanOthers()
    {
        await using var gateway = f.Create(perMinute: 100, authPerMinute: 3);
        var http = gateway.CreateClient();

        var auth = new List<HttpStatusCode>();
        for (var i = 0; i < 5; i++)
            auth.Add((await http.PostAsync("/api/auth/login", new StringContent("{}"))).StatusCode);
        var products = await http.GetAsync("/api/products");

        Assert.Equal(3, auth.Count(s => s == HttpStatusCode.OK));
        Assert.Equal(2, auth.Count(s => s == HttpStatusCode.TooManyRequests));
        Assert.Equal(HttpStatusCode.OK, products.StatusCode);   // у каждого маршрута свой счётчик
    }

    [Fact]
    public async Task RateLimited_Response_HasRetryAfter_AndDoesNotReachDownstream()
    {
        await using var gateway = f.Create(perMinute: 2, authPerMinute: 100);
        var http = gateway.CreateClient();
        await http.GetAsync("/api/search/x");
        await http.GetAsync("/api/search/x");
        var before = f.Services["search"].Calls;

        var blocked = await http.GetAsync("/api/search/x");

        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
        Assert.Equal("60", blocked.Headers.GetValues("Retry-After").Single());
        Assert.Equal(before, f.Services["search"].Calls);
    }

    [Fact]
    public async Task DeadDownstream_GivesBadGateway_NotHang()
    {
        await using var gateway = new WebApplicationFactory<GatewayApi>().WithWebHostBuilder(b =>
        {
            b.UseSetting("Otlp:Endpoint", "");
            b.UseSetting("ReverseProxy:Clusters:catalog:Destinations:d1:Address", "http://127.0.0.1:1");   // там никто не слушает
        });
        var response = await gateway.CreateClient().GetAsync("/api/products");
        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
    }

    [Fact]
    public async Task Health_IsOpen() =>
        Assert.Equal(HttpStatusCode.OK, (await f.Gateway.CreateClient().GetAsync("/health/live")).StatusCode);
}
