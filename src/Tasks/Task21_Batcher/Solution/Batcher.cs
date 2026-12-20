namespace Tasks.Task21_Batcher.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 21. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вызывающие получают задачу общего на пачку TaskCompletionSource.
//
// Без RunContinuationsAsynchronously код после await у всех вызывающих
// выполнился бы прямо внутри SetResult, по очереди, в потоке батчера.
//
// Гонка "таймер против заполнения": обе стороны под lock убирают пачку из
// _current. Кто убрал, тот и отправляет; таймер, увидев другую пачку, выходит.
//
// RunAsync не бросает: ошибка уезжает в TaskCompletionSource, поэтому запуск
// "выстрелил и забыл" здесь безопасен.
//
// В реальном сервисе нужен ещё DisposeAsync, который отправит остаток при
// остановке приложения, и ограничение на число пачек в обработке.
// ============================================================================

public sealed class Batcher<T>
{
    private readonly Lock _lock = new();
    private readonly int _maxSize;
    private readonly TimeSpan _maxDelay;
    private readonly Func<IReadOnlyList<T>, Task> _handler;
    private readonly Func<TimeSpan, CancellationToken, Task> _delayAsync;
    private Batch? _current;

    public Batcher(
        int maxSize,
        TimeSpan maxDelay,
        Func<IReadOnlyList<T>, Task> handler,
        Func<TimeSpan, CancellationToken, Task>? delayAsync = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxSize, 1);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(maxDelay, TimeSpan.Zero);
        ArgumentNullException.ThrowIfNull(handler);
        _maxSize = maxSize;
        _maxDelay = maxDelay;
        _handler = handler;
        _delayAsync = delayAsync ?? Task.Delay;
    }

    public Task AddAsync(T item)
    {
        Batch batch;
        bool isFirst, isFull;

        lock (_lock)
        {
            batch = _current ??= new Batch();
            batch.Items.Add(item);
            isFirst = batch.Items.Count == 1;
            isFull = batch.Items.Count == _maxSize;
            if (isFull) _current = null;
        }

        if (isFull)
        {
            batch.Timer.Cancel();
            _ = RunAsync(batch);
        }
        else if (isFirst)
        {
            _ = FlushLaterAsync(batch);
        }

        return batch.Done.Task;
    }

    private async Task FlushLaterAsync(Batch batch)
    {
        try
        {
            await _delayAsync(_maxDelay, batch.Timer.Token);
        }
        catch (OperationCanceledException) when (batch.Timer.IsCancellationRequested)
        {
            return;
        }

        lock (_lock)
        {
            if (_current != batch) return;
            _current = null;
        }

        await RunAsync(batch);
    }

    private async Task RunAsync(Batch batch)
    {
        try
        {
            await _handler(batch.Items);
            batch.Done.SetResult();
        }
        catch (Exception e)
        {
            batch.Done.SetException(e);
        }
    }

    private sealed class Batch
    {
        public List<T> Items { get; } = [];
        public TaskCompletionSource Done { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public CancellationTokenSource Timer { get; } = new();
    }
}
