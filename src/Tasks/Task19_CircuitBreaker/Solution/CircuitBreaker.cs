namespace Tasks.Task19_CircuitBreaker.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 19. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Таймер не нужен: достаточно запомнить момент размыкания и при следующем
// обращении посмотреть, сколько прошло (ленивый переход).
//
// HalfOpen: флаг _probeInFlight проверяется и ставится под одним lock,
// поэтому пробный вызов ровно один.
//
// "Эпоха" растёт при каждом размыкании и замыкании. Вызов запоминает эпоху
// на входе; если к моменту завершения она другая, результат игнорируется.
//
// action выполняется вне lock: await внутри lock не компилируется, а держать
// замок на время сетевого вызова означало бы пропускать по одному запросу.
//
// В реальном проекте — Polly (там порог задаётся долей ошибок за окно).
// ============================================================================

public enum CircuitState
{
    Closed,
    Open,
    HalfOpen,
}

public sealed class CircuitOpenException() : Exception("Circuit is open.");

public sealed class CircuitBreaker
{
    private readonly Lock _lock = new();
    private readonly int _failureThreshold;
    private readonly TimeSpan _openDuration;
    private readonly TimeProvider _time;

    private int _failures;
    private int _epoch;
    private bool _isOpen;
    private bool _probeInFlight;
    private long _openedAt;

    public CircuitBreaker(int failureThreshold, TimeSpan openDuration, TimeProvider timeProvider)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(failureThreshold, 1);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(openDuration, TimeSpan.Zero);
        ArgumentNullException.ThrowIfNull(timeProvider);
        _failureThreshold = failureThreshold;
        _openDuration = openDuration;
        _time = timeProvider;
    }

    public CircuitState State
    {
        get { lock (_lock) return CurrentState(); }
    }

    public async Task<T> ExecuteAsync<T>(Func<Task<T>> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        var epoch = Enter();

        T result;
        try
        {
            result = await action();
        }
        catch
        {
            OnFailure(epoch);
            throw;
        }

        OnSuccess(epoch);
        return result;
    }

    private CircuitState CurrentState()
    {
        if (!_isOpen) return CircuitState.Closed;
        return _time.GetElapsedTime(_openedAt) >= _openDuration ? CircuitState.HalfOpen : CircuitState.Open;
    }

    private int Enter()
    {
        lock (_lock)
        {
            var state = CurrentState();
            if (state == CircuitState.Open || (state == CircuitState.HalfOpen && _probeInFlight))
                throw new CircuitOpenException();

            if (state == CircuitState.HalfOpen) _probeInFlight = true;
            return _epoch;
        }
    }

    private void OnSuccess(int epoch)
    {
        lock (_lock)
        {
            if (epoch != _epoch) return;

            _failures = 0;
            if (_isOpen) // это был пробный вызов
            {
                _isOpen = false;
                _probeInFlight = false;
                _epoch++;
            }
        }
    }

    private void OnFailure(int epoch)
    {
        lock (_lock)
        {
            if (epoch != _epoch) return;

            if (!_isOpen && ++_failures < _failureThreshold) return;

            _isOpen = true;
            _probeInFlight = false;
            _openedAt = _time.GetTimestamp();
            _epoch++;
        }
    }
}
