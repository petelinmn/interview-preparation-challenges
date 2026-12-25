using System.Collections.Concurrent;
using Shop.BuildingBlocks.Clients;

namespace Shop.IntegrationTests.Infrastructure;

public sealed class FakeCatalog : ICatalogClient
{
    public ConcurrentDictionary<Guid, CatalogProduct> Products { get; } = new();
    public volatile bool Down;

    public CatalogProduct Add(string name, long priceCents, int available)
    {
        var p = new CatalogProduct(Guid.NewGuid(), "sku-" + Guid.NewGuid().ToString("N")[..6], name, priceCents, available);
        Products[p.Id] = p;
        return p;
    }

    public Task<IReadOnlyDictionary<Guid, CatalogProduct>> GetProductsAsync(IEnumerable<Guid> ids, CancellationToken ct = default)
    {
        if (Down)
            throw new DownstreamUnavailableException("catalog", new Exception("тест: каталог лежит"));
        IReadOnlyDictionary<Guid, CatalogProduct> found = ids.Where(Products.ContainsKey).Distinct().ToDictionary(i => i, i => Products[i]);
        return Task.FromResult(found);
    }
}

public sealed class FakeBasket : IBasketClient
{
    public ConcurrentDictionary<Guid, Dictionary<Guid, int>> Baskets { get; } = new();
    public volatile bool Down;

    public void Set(Guid userId, params (Guid ProductId, int Quantity)[] lines) =>
        Baskets[userId] = lines.ToDictionary(l => l.ProductId, l => l.Quantity);

    public Task<IReadOnlyDictionary<Guid, int>> GetBasketAsync(Guid userId, CancellationToken ct = default)
    {
        if (Down)
            throw new DownstreamUnavailableException("basket", new Exception("тест: корзина лежит"));
        IReadOnlyDictionary<Guid, int> lines = Baskets.TryGetValue(userId, out var l) ? new Dictionary<Guid, int>(l) : new Dictionary<Guid, int>();
        return Task.FromResult(lines);
    }

    public Task ClearBasketAsync(Guid userId, CancellationToken ct = default)
    {
        if (Down)
            throw new DownstreamUnavailableException("basket", new Exception("тест: корзина лежит"));
        Baskets.TryRemove(userId, out _);
        return Task.CompletedTask;
    }
}
