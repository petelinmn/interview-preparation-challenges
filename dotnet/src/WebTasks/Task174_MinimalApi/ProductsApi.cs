using System.Collections.Concurrent;

namespace WebTasks.Task174_MinimalApi;

// ============================================================================
// Задача 174: REST на Minimal API
// ============================================================================
//
// MapProducts регистрирует эндпоинты поверх ProductStore (из DI):
//   • GET  /products/{id}  -> 200 с товаром или 404.
//   • POST /products       -> 201, Location: /products/{id}, тело — товар.
//       Пустое имя или цена <= 0 -> 400 (ValidationProblem с ошибками по полям
//       "name" и "price"). Имя уже занято (без учёта регистра) -> 409.
//   • DELETE /products/{id} -> 204 или 404.
// Запросы идут параллельно.
//
// Проверка:  dotnet test tests/WebTasks.Tests --filter "FullyQualifiedName~Task174_"
// ============================================================================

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
    public static void MapProducts(this IEndpointRouteBuilder app) => throw new NotImplementedException();
}
