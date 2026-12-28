namespace Tasks.CodeReview.Task161_ApiClient;

// ============================================================================
// Задача 161 (code review): клиент внешнего API с повторами
// ============================================================================
//
// Во время сбоя у партнёра наш сервис «добил» его повторами и создал
// дубли заказов.
//
// Что должен делать класс:
//   • SendAsync делает не больше MaxAttempts попыток.
//   • Повторяются только временные ответы: 429 и 5xx. Остальные возвращаются
//     сразу.
//   • Паузы между попытками: 1 с, 2 с (через переданную функцию delay).
//   • POST повторяется только если задан idempotencyKey.
//   • После последней попытки возвращается последний ответ.
//   • Отмена не повторяется и прерывает в том числе паузу.
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task161_"
// ============================================================================

public sealed record Request(string Method, string Path, string? IdempotencyKey = null);

public interface ITransport
{
    Task<int> SendAsync(Request request, CancellationToken cancellationToken);
}

public sealed class ApiClient(ITransport transport, Func<TimeSpan, CancellationToken, Task> delay)
{
    public const int MaxAttempts = 3;

    public async Task<int> SendAsync(Request request, CancellationToken cancellationToken = default)
    {
        var status = 0;
        for (var attempt = 0; attempt <= MaxAttempts; attempt++)
        {
            try
            {
                status = await transport.SendAsync(request, cancellationToken);
                if (status == 200)
                    return status;
            }
            catch (Exception)
            {
                status = 503;
            }

            await delay(TimeSpan.FromSeconds(1), CancellationToken.None);
        }

        return status;
    }
}
