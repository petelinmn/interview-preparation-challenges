namespace Tasks.InterviewTasks.Task109_StaleWhileRevalidate.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 109. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Насколько устаревшими могут быть флаги? (refreshInterval —
//     «желательно обновить», maxStaleness — «дальше нельзя».)
//   • Что делать при старте, если сервис конфигурации лежит? (Здесь —
//     ошибка; часто берут значения по умолчанию из кода или из файла.)
//   • Нужно ли обновлять флаги по таймеру, даже если их никто не спрашивает?
//
// Отличие от задачи 99. Там после ttl вызывающий ждёт новую загрузку.
// Здесь между refreshInterval и maxStaleness он сразу получает старое
// значение, а обновление идёт в фоне. Задержка вызывающих почти всегда
// нулевая, и короткий сбой сервиса конфигурации никто не замечает.
// Ждать приходится только при первом вызове и когда данные совсем старые.
//
// Решение под lock, ожидание вне lock. Под lock читаем снимок, считаем
// возраст и при необходимости запускаем загрузку — это быстро. Await под
// lock невозможен (lock не работает с await), а долгий вызов под lock
// заблокировал бы все проверки флагов.
//
// Одна загрузка на всех: _loading хранит задачу текущей загрузки. Фоновое
// обновление и «срочная» загрузка — одна и та же задача, поэтому
// одновременно идёт не больше одной.
//
// Загрузка через TaskCompletionSource + Task.Run: запись о загрузке
// появляется под lock до того, как загрузка может закончиться, а сам
// LoadAll выполняется в пуле, а не внутри lock.
//
// Неожидаемое исключение. Фоновое обновление часто никто не ждёт. Если
// оно упадёт, исключение упавшей задачи «ненаблюдаемо», и при сборке
// мусора сработает TaskScheduler.UnobservedTaskException. Продолжение
// OnlyOnFaulted, читающее t.Exception, помечает его наблюдённым.
//
// Неудача не сдвигает время загрузки: следующий вызов снова увидит
// устаревшие данные и снова попробует обновить. Если сервис лежит долго,
// это ровно одна попытка на каждый вызов после окончания предыдущей
// попытки. Для сильной нагрузки стоит добавить паузу между попытками.
//
// Что обычно спрашивают дальше:
//   • Пауза после неудачной попытки (не чаще раза в N секунд).
//   • Значения по умолчанию при старте без сервиса конфигурации.
//   • Push-обновления (подписка) вместо опроса.
// ============================================================================

public interface IFlagSource
{
    Task<IReadOnlyDictionary<string, bool>> LoadAll(CancellationToken cancellationToken);
}

public class FeatureFlags
{
    private readonly IFlagSource _source;
    private readonly TimeSpan _refreshInterval;
    private readonly TimeSpan _maxStaleness;
    private readonly TimeProvider _time;

    private readonly object _lock = new();
    private Snapshot? _snapshot;
    private Task<Snapshot>? _loading;

    public FeatureFlags(IFlagSource source, TimeSpan refreshInterval, TimeSpan maxStaleness, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(refreshInterval, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxStaleness, refreshInterval);

        _source = source;
        _refreshInterval = refreshInterval;
        _maxStaleness = maxStaleness;
        _time = timeProvider ?? TimeProvider.System;
    }

    public async Task<bool> IsEnabledAsync(string flag, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(flag);
        cancellationToken.ThrowIfCancellationRequested();

        Snapshot? snapshot;
        Task<Snapshot>? mustWait = null;

        lock (_lock)
        {
            snapshot = _snapshot;
            var age = snapshot is null ? (TimeSpan?)null : _time.GetUtcNow() - snapshot.LoadedAt;

            if (age is null || age >= _maxStaleness)
                mustWait = EnsureLoading();          // данных нет или они слишком старые
            else if (age >= _refreshInterval)
                EnsureLoading();                     // отвечаем старым, обновляем в фоне
        }

        if (mustWait is not null)
            snapshot = await mustWait.WaitAsync(cancellationToken);

        return snapshot!.Flags.TryGetValue(flag, out var enabled) && enabled;
    }

    /// <summary>Вызывается под _lock.</summary>
    private Task<Snapshot> EnsureLoading()
    {
        if (_loading is not null)
            return _loading;

        var source = new TaskCompletionSource<Snapshot>(TaskCreationOptions.RunContinuationsAsynchronously);
        _loading = source.Task;

        // Фоновое обновление могут не ждать: помечаем исключение наблюдённым.
        _ = source.Task.ContinueWith(
            static t => _ = t.Exception,
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);

        _ = Task.Run(() => LoadAsync(source));
        return source.Task;
    }

    private async Task LoadAsync(TaskCompletionSource<Snapshot> source)
    {
        try
        {
            var flags = await _source.LoadAll(CancellationToken.None);
            var snapshot = new Snapshot(
                new Dictionary<string, bool>(flags, StringComparer.OrdinalIgnoreCase),
                _time.GetUtcNow());

            lock (_lock)
            {
                _snapshot = snapshot;
                _loading = null;
            }

            source.SetResult(snapshot);
        }
        catch (Exception e)
        {
            lock (_lock)
                _loading = null; // старый снимок (если был) остаётся

            source.SetException(e);
        }
    }

    private sealed record Snapshot(IReadOnlyDictionary<string, bool> Flags, DateTimeOffset LoadedAt);
}
