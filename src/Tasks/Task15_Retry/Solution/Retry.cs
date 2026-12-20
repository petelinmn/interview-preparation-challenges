namespace Tasks.Task15_Retry.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 15. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Thread.Sleep занимает поток пула на всё время паузы. await Task.Delay
// освобождает поток: пауза — это просто таймер.
//
// Фильтр when проверяется ДО раскрутки стека. Если повторять нельзя (или это
// последняя попытка), catch не срабатывает и исключение уходит наружу само,
// со своим исходным стеком. "throw ex;" стек бы потерял.
//
// Паузу ждём после catch-блока ровно тогда, когда будет следующая попытка.
//
// Повторять безопасно только идемпотентные операции: повторный POST "списать
// деньги" может списать дважды.
//
// В реальном проекте — Polly / Microsoft.Extensions.Http.Resilience, и к паузе
// добавляют случайный разброс (jitter), чтобы клиенты не повторяли синхронно.
// ============================================================================

public static class Retry
{
    public static async Task<T> ExecuteAsync<T>(
        Func<CancellationToken, Task<T>> action,
        int maxAttempts,
        TimeSpan delay,
        Func<Exception, bool>? shouldRetry = null,
        Func<TimeSpan, CancellationToken, Task>? delayAsync = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxAttempts, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(delay, TimeSpan.Zero);
        delayAsync ??= Task.Delay;

        for (var attempt = 1; ; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                return await action(cancellationToken);
            }
            catch (Exception e) when (attempt < maxAttempts
                                      && !cancellationToken.IsCancellationRequested
                                      && (shouldRetry?.Invoke(e) ?? true))
            {
                // пойдём на следующую попытку
            }

            await delayAsync(delay, cancellationToken);
            delay *= 2;
        }
    }
}
