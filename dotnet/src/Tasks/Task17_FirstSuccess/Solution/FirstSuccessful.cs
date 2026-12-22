namespace Tasks.Task17_FirstSuccess.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 17. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Task.WhenAny возвращает первую ЗАВЕРШИВШУЮСЯ задачу (успех, ошибка или
// отмена) и сам не бросает. Результат надо проверить отдельным await.
//
// Связанный CancellationTokenSource отменяется и внешним токеном, и нами
// после первого успеха.
//
// Start объявлен async, поэтому синхронное исключение источника превращается
// в упавшую задачу и не мешает запустить остальные.
//
// Исключения проигравших никто не ждёт. Чтобы они не попали в
// TaskScheduler.UnobservedTaskException, обращаемся к task.Exception.
// ============================================================================

public static class FirstSuccessful
{
    public static async Task<T> GetAsync<T>(
        IReadOnlyList<Func<CancellationToken, Task<T>>> sources,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sources);
        if (sources.Count == 0)
            throw new ArgumentException("At least one source is required.", nameof(sources));
        cancellationToken.ThrowIfCancellationRequested();

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var pending = sources.Select(source => Start(source, cts.Token)).ToList();
        var errors = new List<Exception>();

        try
        {
            while (pending.Count > 0)
            {
                var finished = await Task.WhenAny(pending).WaitAsync(cancellationToken);
                pending.Remove(finished);

                try
                {
                    return await finished;
                }
                catch (Exception e)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    errors.Add(e);
                }
            }

            throw new AggregateException(errors);
        }
        finally
        {
            cts.Cancel();
            foreach (var loser in pending)
                _ = loser.ContinueWith(t => _ = t.Exception, TaskContinuationOptions.OnlyOnFaulted);
        }
    }

    private static async Task<T> Start<T>(Func<CancellationToken, Task<T>> source, CancellationToken token) =>
        await source(token);
}
