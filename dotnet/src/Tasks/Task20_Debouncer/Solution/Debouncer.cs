namespace Tasks.Task20_Debouncer.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 20. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Паузу прерывает отмена токена, переданного в Task.Delay.
//
// Пауза могла уже закончиться, когда пришёл новый вызов: Cancel тогда ничего
// не прервёт. Поэтому после паузы под lock проверяем, что в поле всё ещё наш
// источник, и "забираем" его — после этого action уже не отменить.
//
// Cancel() вызываем вне lock: он синхронно выполняет подписанные колбэки,
// а чужой код под своим замком запускать не стоит.
//
// Dispose у CancellationTokenSource здесь не обязателен: у него нет ни
// таймера, ни связи с другими токенами.
// ============================================================================

public sealed class Debouncer
{
    private readonly Lock _lock = new();
    private readonly TimeSpan _delay;
    private readonly Func<TimeSpan, CancellationToken, Task> _delayAsync;
    private CancellationTokenSource? _pending;

    public Debouncer(TimeSpan delay, Func<TimeSpan, CancellationToken, Task>? delayAsync = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(delay, TimeSpan.Zero);
        _delay = delay;
        _delayAsync = delayAsync ?? Task.Delay;
    }

    public async Task<bool> DebounceAsync(Func<Task> action)
    {
        ArgumentNullException.ThrowIfNull(action);

        var mine = new CancellationTokenSource();
        Replace(mine);

        try
        {
            await _delayAsync(_delay, mine.Token);
        }
        catch (OperationCanceledException) when (mine.IsCancellationRequested)
        {
            return false;
        }

        lock (_lock)
        {
            if (_pending != mine) return false;
            _pending = null;
        }

        await action();
        return true;
    }

    public void Cancel() => Replace(null);

    private void Replace(CancellationTokenSource? next)
    {
        CancellationTokenSource? previous;
        lock (_lock)
        {
            previous = _pending;
            _pending = next;
        }

        previous?.Cancel();
    }
}
