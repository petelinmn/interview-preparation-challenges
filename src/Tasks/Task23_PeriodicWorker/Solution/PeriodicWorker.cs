namespace Tasks.Task23_PeriodicWorker.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 23. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Timer с async-лямбдой — это async void: таймер не ждёт окончания работы
// (запуски накладываются), а необработанное исключение роняет процесс.
//
// Задача цикла — единственный способ дождаться его окончания в StopAsync.
//
// OperationCanceledException после StopAsync — это штатная остановка. Тот же
// тип без отмены (таймаут внутри work) — обычная ошибка для onError.
//
// В ASP.NET Core то же самое делают BackgroundService и PeriodicTimer.
// PeriodicTimer держит расписание по часам, а не паузу после завершения.
// ============================================================================

public sealed class PeriodicWorker
{
    private readonly Lock _lock = new();
    private readonly CancellationTokenSource _cts = new();
    private readonly Func<CancellationToken, Task> _work;
    private readonly TimeSpan _interval;
    private readonly Action<Exception>? _onError;
    private readonly Func<TimeSpan, CancellationToken, Task> _delayAsync;
    private Task? _loop;
    private bool _stopped;

    public PeriodicWorker(
        Func<CancellationToken, Task> work,
        TimeSpan interval,
        Action<Exception>? onError = null,
        Func<TimeSpan, CancellationToken, Task>? delayAsync = null)
    {
        ArgumentNullException.ThrowIfNull(work);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(interval, TimeSpan.Zero);
        _work = work;
        _interval = interval;
        _onError = onError;
        _delayAsync = delayAsync ?? Task.Delay;
    }

    public void Start()
    {
        lock (_lock)
        {
            if (_loop is not null || _stopped)
                throw new InvalidOperationException("Worker can be started only once.");
            _loop = Task.Run(RunAsync);
        }
    }

    public Task StopAsync()
    {
        Task loop;
        lock (_lock)
        {
            _stopped = true;
            loop = _loop ?? Task.CompletedTask;
        }

        _cts.Cancel();
        return loop;
    }

    private async Task RunAsync()
    {
        var token = _cts.Token;

        while (!token.IsCancellationRequested)
        {
            try
            {
                await _work(token);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                break;
            }
            catch (Exception e)
            {
                _onError?.Invoke(e);
            }

            try
            {
                await _delayAsync(_interval, token);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                break;
            }
        }
    }
}
