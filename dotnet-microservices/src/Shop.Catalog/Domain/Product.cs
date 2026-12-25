using Shop.Contracts.Messages;

namespace Shop.Catalog.Domain;

public sealed class Product
{
    public Guid Id { get; set; }
    public string Sku { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public long PriceCents { get; set; }
    public int Stock { get; set; }
    public int Reserved { get; set; }
    public long Version { get; set; }

    /// <summary>Сколько можно ещё продать: остаток минус резерв под неоплаченные заказы.</summary>
    public int Available => Stock - Reserved;

    public bool TryReserve(int quantity)
    {
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity));
        if (Available < quantity)
            return false;
        Reserved += quantity;
        Version++;
        return true;
    }

    public void Release(int quantity)
    {
        if (quantity <= 0 || quantity > Reserved)
            throw new InvalidOperationException($"Нельзя снять резерв {quantity}: зарезервировано {Reserved}");
        Reserved -= quantity;
        Version++;
    }

    /// <summary>Заказ оплачен: резерв превращается в окончательное списание со склада.</summary>
    public void CommitReservation(int quantity)
    {
        if (quantity <= 0 || quantity > Reserved || quantity > Stock)
            throw new InvalidOperationException($"Нельзя списать {quantity}: остаток {Stock}, резерв {Reserved}");
        Reserved -= quantity;
        Stock -= quantity;
        Version++;
    }

    public ProductChanged ToEvent() => new(Id, Sku, Name, Description, PriceCents, Available, Version);
}

public sealed class StockReservation
{
    public Guid OrderId { get; set; }
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
}

public static class StockLines
{
    /// <summary>Склеивает повторяющиеся товары в одну строку (две позиции одного товара не должны проверяться по отдельности).</summary>
    public static IReadOnlyList<(Guid ProductId, int Quantity)> Merge(IEnumerable<OrderLine> lines)
    {
        var result = new Dictionary<Guid, int>();
        foreach (var l in lines)
        {
            if (l.Quantity <= 0)
                throw new ArgumentException($"Количество должно быть положительным: {l.Quantity}", nameof(lines));
            result[l.ProductId] = checked(result.GetValueOrDefault(l.ProductId) + l.Quantity);
        }

        return result.OrderBy(p => p.Key).Select(p => (p.Key, p.Value)).ToList();
    }
}

public static class ProductValidation
{
    public static Dictionary<string, string[]> Validate(string? sku, string? name, decimal price, int stock)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(sku) || sku.Length > 64)
            errors["sku"] = ["Артикул обязателен, не длиннее 64 символов"];
        if (string.IsNullOrWhiteSpace(name) || name.Length > 200)
            errors["name"] = ["Название обязательно, не длиннее 200 символов"];
        if (price <= 0 || price * 100m != decimal.Truncate(price * 100m))
            errors["price"] = ["Цена должна быть больше нуля, не больше двух знаков после запятой"];
        if (stock < 0)
            errors["stock"] = ["Остаток не может быть отрицательным"];
        return errors;
    }
}
