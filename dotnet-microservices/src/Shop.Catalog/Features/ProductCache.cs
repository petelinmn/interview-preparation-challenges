using Shop.BuildingBlocks;
using Shop.BuildingBlocks.Caching;
using Shop.Catalog.Domain;

namespace Shop.Catalog.Features;

public sealed record ProductDto(Guid Id, string Sku, string Name, string Description, decimal Price, int Available, long Version)
{
    public static ProductDto From(Product p) =>
        new(p.Id, p.Sku, p.Name, p.Description, Money.FromCents(p.PriceCents), p.Available, p.Version);
}

/// <summary>Cache-aside для карточки товара: читаем из Redis, при промахе из базы; при любом изменении ключ удаляем.</summary>
public sealed class ProductCache(IJsonCache cache)
{
    public static readonly TimeSpan Ttl = TimeSpan.FromSeconds(30);   // короткий TTL ограничивает устаревание при гонке «удалили, а читатель успел записать старое»

    public static string Key(Guid id) => $"catalog:product:{id}";

    public Task<ProductDto?> GetAsync(Guid id, CancellationToken ct) => cache.GetAsync<ProductDto>(Key(id), ct);

    public Task SetAsync(ProductDto dto, CancellationToken ct) => cache.SetAsync(Key(dto.Id), dto, Ttl, ct);

    public async Task InvalidateAsync(IEnumerable<Guid> ids, CancellationToken ct = default)
    {
        foreach (var id in ids)
            await cache.RemoveAsync(Key(id), ct);
    }
}
