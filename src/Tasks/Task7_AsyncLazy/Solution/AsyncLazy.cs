namespace Tasks.Task7_AsyncLazy.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 7. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Почему не new Lazy<Task<T>>(factory)?
//   Lazy запоминает то, что вернула фабрика, — то есть Task. Если задача
//   упала, Lazy навсегда отдаёт упавшую задачу: один сетевой сбой при
//   старте, и сервис сломан до перезапуска. Требование 3 это запрещает.
//   (А если фабрика бросила синхронно, Lazy в режиме ExecutionAndPublication
//   тоже кэширует исключение.)
//
// Решение: храним задачу ТЕКУЩЕЙ попытки (через TaskCompletionSource).
// Под коротким lock'ом решаем: отдать текущую или начать новую попытку
// (если задачи ещё нет или прошлая попытка упала/отменена).
//
// Почему фабрика запускается ВНЕ lock'а:
//   синхронная часть фабрики (до первого await) может быть долгой или
//   сама обратиться к другому AsyncLazy — под lock'ом это блокировки
//   и риск deadlock. Lock защищает только выбор/замену поля.
//
// Почему TaskCompletionSource, а не просто _task = factory():
//   задачу нужно положить в поле ДО вызова фабрики (иначе второй поток
//   успеет запустить свою попытку), а вызывать фабрику под lock'ом мы не
//   хотим. TCS даёт "пустую" задачу, которую завершим позже.
//   RunContinuationsAsynchronously — чтобы продолжения ожидающих не
//   выполнялись синхронно внутри нашего TrySetResult.
//
// Режимы Lazy<T>:
//   • ExecutionAndPublication (по умолчанию) — фабрика один раз, под lock'ом;
//   • PublicationOnly — фабрику могут вызвать несколько потоков, побеждает первый результат;
//   • None — без синхронизации.
// ============================================================================

public sealed class AsyncLazy<T>
{
    private readonly Func<Task<T>> _factory;
    private readonly Lock _sync = new();
    private TaskCompletionSource<T>? _current;

    public AsyncLazy(Func<Task<T>> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    public bool IsValueCreated
    {
        get
        {
            lock (_sync)
                return _current?.Task.IsCompletedSuccessfully == true;
        }
    }

    public Task<T> GetValueAsync(CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled<T>(cancellationToken);

        TaskCompletionSource<T>? started = null;
        Task<T> task;

        lock (_sync)
        {
            // Попытки ещё не было, или прошлая упала -> новая попытка.
            // Незавершённую или успешную задачу отдаём как есть.
            if (_current is null || _current.Task.IsFaulted || _current.Task.IsCanceled)
                _current = started = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);

            task = _current.Task;
        }

        if (started is not null)
            _ = RunFactoryAsync(started); // ошибки уходят в TCS, сам метод не бросает

        // Отменяется только ожидание этого вызывающего; при default-токене вернётся сама task
        return task.WaitAsync(cancellationToken);
    }

    private async Task RunFactoryAsync(TaskCompletionSource<T> tcs)
    {
        try
        {
            // _factory() внутри try — ловим и синхронный throw до возврата Task
            tcs.TrySetResult(await _factory().ConfigureAwait(false));
        }
        catch (OperationCanceledException ex)
        {
            tcs.TrySetCanceled(ex.CancellationToken);
        }
        catch (Exception ex)
        {
            tcs.TrySetException(ex);
        }
    }
}
