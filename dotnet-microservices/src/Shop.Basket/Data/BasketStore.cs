using StackExchange.Redis;
using Microsoft.Extensions.Options;
using Shop.BuildingBlocks.Messaging;

namespace Shop.Basket.Data;

public interface IBasketStore
{
    Task<IReadOnlyDictionary<Guid, int>> GetAsync(Guid userId);
    Task SetAsync(Guid userId, Guid productId, int quantity);
    Task RemoveAsync(Guid userId, Guid productId);
    Task ClearAsync(Guid userId);
}

/// <summary>Корзина — хеш Redis: поле = productId, значение = количество. TTL продлевается при каждой записи.</summary>
public sealed class RedisBasketStore(IConnectionMultiplexer redis, IOptions<InfraOptions> infra) : IBasketStore
{
    public static readonly TimeSpan Ttl = TimeSpan.FromDays(7);

    public string Key(Guid userId) => infra.Value.Name($"basket:{userId}");

    public async Task<IReadOnlyDictionary<Guid, int>> GetAsync(Guid userId)
    {
        var entries = await redis.GetDatabase().HashGetAllAsync(Key(userId));
        return entries.ToDictionary(e => Guid.Parse((string)e.Name!), e => (int)e.Value);
    }

    public async Task SetAsync(Guid userId, Guid productId, int quantity)
    {
        var db = redis.GetDatabase();
        var key = Key(userId);
        // Транзакция Redis: запись и продление TTL либо выполняются вместе, либо нет.
        var tx = db.CreateTransaction();
        _ = tx.HashSetAsync(key, productId.ToString(), quantity);
        _ = tx.KeyExpireAsync(key, Ttl);
        await tx.ExecuteAsync();
    }

    public Task RemoveAsync(Guid userId, Guid productId) =>
        redis.GetDatabase().HashDeleteAsync(Key(userId), productId.ToString());

    public Task ClearAsync(Guid userId) => redis.GetDatabase().KeyDeleteAsync(Key(userId));
}
