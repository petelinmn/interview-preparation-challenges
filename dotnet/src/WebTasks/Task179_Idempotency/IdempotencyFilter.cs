using System.Collections.Concurrent;

namespace WebTasks.Task179_Idempotency;

// ============================================================================
// Задача 179: endpoint filter: Idempotency-Key
// ============================================================================
//
// IdempotencyFilter вешается на POST-эндпоинт. Эндпоинты возвращают IResult с
// телом (Results.Ok(value), Results.Created(...)).
//   • Нет заголовка Idempotency-Key -> 400, эндпоинт не вызывается.
//   • Первый запрос с ключом выполняется; повтор с тем же ключом возвращает
//     тот же статус и тело, эндпоинт не вызывается.
//   • Два одновременных запроса с одним ключом: эндпоинт выполняется один раз,
//     оба получают его ответ.
//   • Если эндпоинт упал исключением, ключ освобождается.
// Фильтр создаётся на каждый запрос, поэтому общее состояние — в
// IdempotencyStore (singleton из DI).
//
// Проверка:  dotnet test tests/WebTasks.Tests --filter "FullyQualifiedName~Task179_"
// ============================================================================

public sealed class IdempotencyStore
{
    public ConcurrentDictionary<string, Lazy<Task<object?>>> Results { get; } = new();
}

public sealed class IdempotencyFilter(IdempotencyStore store) : IEndpointFilter
{
    public ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next) =>
        throw new NotImplementedException();
}
