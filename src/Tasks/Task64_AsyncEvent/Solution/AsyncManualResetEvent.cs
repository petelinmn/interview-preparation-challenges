namespace Tasks.Task64_AsyncEvent.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 64. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Состояние события — это одна TaskCompletionSource. "Установлено" значит её
// задача завершена. Все ожидающие просто ждут ОДНУ И ТУ ЖЕ задачу, поэтому
// Set() освобождает их разом одним TrySetResult.
//
// Reset(): завершённую задачу вернуть в "не завершено" нельзя, поэтому
// подставляем новый источник. Уже ждавшие старую задачу остаются освобождёнными.
// Если событие и так сброшено, Reset ничего не делает (иначе потеряли бы
// текущих ожидающих).
//
// RunContinuationsAsynchronously: без него продолжения всех ожидающих
// выполнились бы прямо внутри TrySetResult, то есть в потоке, вызвавшем Set()
// (возможно, под чужим lock'ом), по очереди. Один медленный ожидающий
// задержал бы остальных и сам Set.
//
// Отмена одного ожидающего: Task.WaitAsync(ct) возвращает новую задачу-обёртку,
// которая завершается по токену, не трогая общую задачу и других ожидающих.
//
// lock защищает только подмену поля _source; сами операции над источником
// потокобезопасны.
// ============================================================================

public sealed class AsyncManualResetEvent
{
    private readonly Lock _lock = new();
    private TaskCompletionSource _source;

    public AsyncManualResetEvent(bool initialState = false)
    {
        _source = NewSource();
        if (initialState) _source.SetResult();
    }

    public bool IsSet
    {
        get
        {
            lock (_lock) return _source.Task.IsCompleted;
        }
    }

    public void Set()
    {
        TaskCompletionSource source;
        lock (_lock) source = _source;

        source.TrySetResult();
    }

    public void Reset()
    {
        lock (_lock)
        {
            if (_source.Task.IsCompleted)
                _source = NewSource();
        }
    }

    public Task WaitAsync(CancellationToken cancellationToken = default)
    {
        Task task;
        lock (_lock) task = _source.Task;

        if (task.IsCompleted || !cancellationToken.CanBeCanceled) return task;
        return task.WaitAsync(cancellationToken);
    }

    private static TaskCompletionSource NewSource() => new(TaskCreationOptions.RunContinuationsAsynchronously);
}
