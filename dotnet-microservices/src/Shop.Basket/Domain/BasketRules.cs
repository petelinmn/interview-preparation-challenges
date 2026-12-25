using Shop.BuildingBlocks.Clients;

namespace Shop.Basket.Domain;

public sealed record BasketLineView(Guid ProductId, string? Name, int Quantity, decimal? UnitPrice, decimal? LineTotal, int? Available);

public sealed record BasketView(IReadOnlyList<BasketLineView> Lines, decimal Total, bool Degraded);

public static class BasketRules
{
    public const int MaxQuantity = 99;
    public const int MaxLines = 50;

    public static string? ValidateQuantity(int quantity) =>
        quantity is < 0 or > MaxQuantity ? $"Количество должно быть от 0 до {MaxQuantity}" : null;

    /// <summary>Собирает представление корзины. Товар, которого уже нет в каталоге, из корзины пропускается; недоступность каталога — деградация (цены неизвестны).</summary>
    public static BasketView BuildView(IReadOnlyDictionary<Guid, int> lines, IReadOnlyDictionary<Guid, CatalogProduct>? catalog)
    {
        if (catalog is null)
        {
            var bare = lines.OrderBy(l => l.Key).Select(l => new BasketLineView(l.Key, null, l.Value, null, null, null)).ToList();
            return new BasketView(bare, 0m, Degraded: true);
        }

        var views = new List<BasketLineView>();
        long totalCents = 0;
        foreach (var (productId, quantity) in lines.OrderBy(l => l.Key))
        {
            if (!catalog.TryGetValue(productId, out var p))
                continue;
            var lineCents = checked(p.PriceCents * quantity);
            totalCents = checked(totalCents + lineCents);
            views.Add(new BasketLineView(productId, p.Name, quantity, p.PriceCents / 100m, lineCents / 100m, p.Available));
        }

        return new BasketView(views, totalCents / 100m, Degraded: false);
    }
}
