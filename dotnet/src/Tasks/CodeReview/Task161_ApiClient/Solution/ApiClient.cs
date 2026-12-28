namespace Tasks.CodeReview.Task161_ApiClient.Solution;

// Замечания к исходному коду:
//   1. attempt <= MaxAttempts — на одну попытку больше.
//   2. Повторяются все не-200, включая 400, 404 и 201.
//   3. Фиксированная пауза, и есть лишняя после последней попытки.
//   4. Повтор POST без ключа идемпотентности создаёт дубли.
//   5. catch (Exception) ловит отмену; в delay не передан токен.
//   В настоящем коде добавь jitter и circuit breaker (или Polly /
//   Microsoft.Extensions.Http.Resilience).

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
        var canRetry = request.Method != "POST" || request.IdempotencyKey is not null;

        for (var attempt = 1; ; attempt++)
        {
            var status = await transport.SendAsync(request, cancellationToken);
            var transient = status is 429 or >= 500;
            if (!transient || !canRetry || attempt == MaxAttempts)
                return status;

            await delay(TimeSpan.FromSeconds(1 << (attempt - 1)), cancellationToken);
        }
    }
}
