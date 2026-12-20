namespace Tasks.Task27_CallbackToTask.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 27. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// TaskCompletionSource — это Task, результат которого задаёт твой код.
//
// SetResult на уже завершённой задаче бросает, TrySetResult возвращает false.
// Повторный callback и гонка с отменой требуют именно Try-версий.
//
// Без RunContinuationsAsynchronously код после await выполнится прямо внутри
// TrySetResult, то есть в потоке библиотеки, и может его заблокировать.
//
// Регистрацию на токене обязательно освобождаем (using): иначе долгоживущий
// токен копит ссылки на все прошлые запросы.
// ============================================================================

public static class CallbackAdapter
{
    public static async Task<string> RequestAsync(
        Action<string, Action<string?, Exception?>> begin,
        string query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(begin);
        ArgumentNullException.ThrowIfNull(query);
        cancellationToken.ThrowIfCancellationRequested();

        var source = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var registration = cancellationToken.Register(() => source.TrySetCanceled(cancellationToken));

        begin(query, (result, error) =>
        {
            if (error is null) source.TrySetResult(result!);
            else source.TrySetException(error);
        });

        return await source.Task;
    }
}
