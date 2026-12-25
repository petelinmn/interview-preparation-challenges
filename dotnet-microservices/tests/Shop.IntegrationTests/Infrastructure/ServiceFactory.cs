using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Shop.BuildingBlocks.Security;

namespace Shop.IntegrationTests.Infrastructure;

/// <summary>Запускает настоящий сервис в памяти (TestServer) против инфраструктуры из compose.</summary>
public sealed class ServiceFactory<TEntry>(
    ShopInfra infra,
    string service,
    Dictionary<string, string?>? extraSettings = null,
    Action<IServiceCollection>? configureServices = null) : WebApplicationFactory<TEntry> where TEntry : class
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        foreach (var (key, value) in infra.Settings(service))
            builder.UseSetting(key, value);
        if (extraSettings is not null)
            foreach (var (key, value) in extraSettings)
                builder.UseSetting(key, value);
        if (configureServices is not null)
            builder.ConfigureTestServices(configureServices);
    }

    public T Service<T>() where T : notnull => Services.GetRequiredService<T>();
}

public static class TestTokens
{
    private static readonly JwtTokenFactory Factory = new(new JwtOptions().WithDevKeysIfAllowed(isProduction: false));

    public static string Admin(Guid? userId = null) => Factory.Create(userId ?? Guid.NewGuid(), "admin@shop.test", [Roles.Admin, Roles.User]);

    public static string User(Guid? userId = null) => Factory.Create(userId ?? Guid.NewGuid(), "user@shop.test", [Roles.User]);

    public static HttpClient WithToken(this HttpClient client, string token)
    {
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
