using System.Collections.Concurrent;

namespace WebTasks.Task174_MinimalApi.Solution;

// Коды ответа — часть контракта. Уникальность проверяется одной атомарной
// операцией: «сначала Any, потом Add» пропустит дубли. Ограничение {id:int}
// даёт 404 на /products/abc.

public sealed record Product(int Id, string Name, decimal Price);

public sealed record NewProduct(string? Name, decimal Price);

public sealed class ProductStore
{
    private int _lastId;

    // Ключ — имя без учёта регистра: TryAdd атомарно проверяет уникальность.
    public ConcurrentDictionary<string, Product> ByName { get; } = new(StringComparer.OrdinalIgnoreCase);

    public int NextId() => Interlocked.Increment(ref _lastId);
}

public static class ProductsApi
{
    public static void MapProducts(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/products");

        group.MapGet("/{id:int}", (int id, ProductStore store) =>
            store.ByName.Values.FirstOrDefault(p => p.Id == id) is { } product
                ? Results.Ok(product)
                : Results.NotFound());

        group.MapPost("/", (NewProduct input, ProductStore store) =>
        {
            var errors = new Dictionary<string, string[]>();
            if (string.IsNullOrWhiteSpace(input.Name)) errors["name"] = ["Имя обязательно"];
            if (input.Price <= 0) errors["price"] = ["Цена должна быть положительной"];
            if (errors.Count > 0) return Results.ValidationProblem(errors);

            var product = new Product(store.NextId(), input.Name!.Trim(), input.Price);
            return store.ByName.TryAdd(product.Name, product)
                ? Results.Created($"/products/{product.Id}", product)
                : Results.Conflict();
        });

        group.MapDelete("/{id:int}", (int id, ProductStore store) =>
        {
            var found = store.ByName.FirstOrDefault(p => p.Value.Id == id);
            return found.Key is not null && store.ByName.TryRemove(found)
                ? Results.NoContent()
                : Results.NotFound();
        });
    }
}
