namespace Tasks.Task26_Timeout.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 26. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// WaitAsync прекращает только ОЖИДАНИЕ. Сама операция продолжает работать,
// пока не увидит отменённый токен, — отмена в .NET кооперативная.
//
// WaitAsync сам различает причины: время вышло — TimeoutException, отменён
// токен — OperationCanceledException.
//
// Исключение брошенной задачи читаем через task.Exception, чтобы оно не
// всплыло в TaskScheduler.UnobservedTaskException.
//
// StartAsync объявлен async: синхронное исключение операции становится
// упавшей задачей.
// ============================================================================

public static class WithTimeout
{
    public static async Task<T> RunAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(timeout, TimeSpan.Zero);
        cancellationToken.ThrowIfCancellationRequested();

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var task = StartAsync(operation, cts.Token);

        try
        {
            return await task.WaitAsync(timeout, cancellationToken);
        }
        finally
        {
            if (!task.IsCompleted)
            {
                cts.Cancel();
                _ = task.ContinueWith(t => _ = t.Exception, TaskContinuationOptions.OnlyOnFaulted);
            }
        }
    }

    private static async Task<T> StartAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken token) =>
        await operation(token);
}
