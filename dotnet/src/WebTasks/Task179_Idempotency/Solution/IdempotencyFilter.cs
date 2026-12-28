using System.Collections.Concurrent;

namespace WebTasks.Task179_Idempotency.Solution;

// GetOrAdd с Lazy<Task> даёт «один запуск на ключ» без замков. IResult можно
// выполнить повторно: он хранит значение и статус.
// В проде состояние лежит в БД или Redis с TTL, ключ привязан к пользователю,
// и сверяется хэш тела запроса.

public sealed class IdempotencyStore
{
    public ConcurrentDictionary<string, Lazy<Task<object?>>> Results { get; } = new();
}

public sealed class IdempotencyFilter(IdempotencyStore store) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var request = context.HttpContext.Request;
        var header = request.Headers["Idempotency-Key"].ToString();
        if (header.Length == 0)
            return Results.BadRequest("Нужен заголовок Idempotency-Key");

        var key = $"{request.Path} {header}";
        var entry = store.Results.GetOrAdd(key, _ => new Lazy<Task<object?>>(async () => await next(context)));
        try
        {
            return await entry.Value;
        }
        catch
        {
            store.Results.TryRemove(KeyValuePair.Create(key, entry));
            throw;
        }
    }
}
