using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shop.BuildingBlocks.Messaging;
using StackExchange.Redis;

namespace Shop.BuildingBlocks.Caching;

public interface IJsonCache
{
    Task<T?> GetAsync<T>(string key, CancellationToken ct = default);
    Task SetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken ct = default);
    Task RemoveAsync(string key, CancellationToken ct = default);
}

/// <summary>
/// Кэш поверх Redis. Кэш — это оптимизация, а не источник правды: если Redis недоступен, чтение «промахивается»,
/// а запись молча пропускается, и сервис продолжает работать на базе.
/// </summary>
public sealed class RedisJsonCache(IConnectionMultiplexer redis, IOptions<InfraOptions> infra, ILogger<RedisJsonCache> log)
    : IJsonCache
{
    private string Key(string key) => infra.Value.Name(key);

    public async Task<T?> GetAsync<T>(string key, CancellationToken ct = default)
    {
        try
        {
            var value = await redis.GetDatabase().StringGetAsync(Key(key));
            return value.IsNullOrEmpty ? default : Json.Deserialize<T>((string)value!);
        }
        catch (Exception e) when (e is RedisException or TimeoutException)
        {
            log.LogWarning(e, "Redis недоступен: чтение {Key} пропущено", key);
            return default;
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken ct = default)
    {
        try
        {
            await redis.GetDatabase().StringSetAsync(Key(key), Json.Serialize(value!), ttl);
        }
        catch (Exception e) when (e is RedisException or TimeoutException)
        {
            log.LogWarning(e, "Redis недоступен: запись {Key} пропущена", key);
        }
    }

    public async Task RemoveAsync(string key, CancellationToken ct = default)
    {
        try
        {
            await redis.GetDatabase().KeyDeleteAsync(Key(key));
        }
        catch (Exception e) when (e is RedisException or TimeoutException)
        {
            log.LogWarning(e, "Redis недоступен: удаление {Key} пропущено", key);
        }
    }
}

public static class RedisExtensions
{
    /// <summary>Подключение к Redis создаётся при первом обращении; abortConnect=false не роняет старт сервиса.</summary>
    public static IServiceCollection AddShopRedis(this IServiceCollection services, IConfiguration cfg)
    {
        var cs = cfg.GetConnectionString("Redis") ?? "localhost:56379";
        services.AddSingleton<IConnectionMultiplexer>(_ =>
        {
            var options = ConfigurationOptions.Parse(cs);
            options.AbortOnConnectFail = false;
            options.ConnectTimeout = 5000;
            options.SyncTimeout = 2000;
            options.AsyncTimeout = 2000;
            return ConnectionMultiplexer.Connect(options);
        });
        services.AddSingleton<IJsonCache, RedisJsonCache>();
        return services;
    }
}
