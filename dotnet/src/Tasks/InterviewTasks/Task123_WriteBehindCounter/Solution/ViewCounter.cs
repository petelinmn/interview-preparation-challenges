namespace Tasks.InterviewTasks.Task123_WriteBehindCounter.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 123. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Сколько данных можно потерять при падении процесса? Всё, что
//     в памяти и ещё не отправлено, пропадёт. Для просмотров это обычно
//     допустимо, для денег — нет.
//   • Серверов несколько? Каждый копит своё и шлёт «прибавить», а не
//     «установить», — тогда всё сходится. Поэтому в API AddBatch, а не Set.
//   • Как часто сбрасывать? Обычно по таймеру (раз в секунду) и по размеру.
//     Таймер оставлен вызывающему (hosted service), размер — здесь.
//
// Подмена словаря. Самое важное место:
//
//   lock { snapshot = _pending; _pending = new(); }
//
// Под одним lock со всеми Increment. Любой инкремент попадёт либо
// в snapshot (если успел до подмены), либо в новый словарь. Потерять его
// негде. Вариант «прочитать всё, отправить, потом Clear()» теряет
// инкременты, пришедшие между чтением и очисткой.
//
// snapshot после подмены больше никто не меняет. Поэтому AddBatch может
// спокойно его хранить или читать асинхронно. Это требование 3.
//
// Ошибка отправки. Дельты из snapshot прибавляются обратно в _pending
// к тем, что пришли за время отправки. Сумма та же — ничего не потеряно
// и не задвоено. Тонкость: если база на самом деле записала пачку,
// но ответ не дошёл (таймаут), при повторе будет задвоение. Защита —
// идемпотентный ключ пачки, хороший вопрос на собеседовании.
//
// Одна отправка за раз — SemaphoreSlim(1, 1). Две параллельные пачки
// не опасны для сумм, но почти пустая вторая пачка — пустая нагрузка
// на базу, а порядок ошибок и возвратов становится сложнее.
//
// Фоновая отправка. Increment не должен ждать: он вызывается из запроса
// пользователя. Поэтому отправка уходит в Task.Run. Если вызвать
// FlushAsync прямо из Increment без Task.Run, синхронная часть AddBatch
// (сериализация, открытие соединения) выполнилась бы в потоке запроса.
// Флаг _autoFlushRunning под тем же lock не даёт запустить десяток
// фоновых отправок подряд, пока первая не закончилась. Ошибки фоновой
// отправки ловятся внутри: иначе исключение задачи, которую никто не ждёт,
// стало бы ненаблюдаемым.
//
// Dispose. Флаг _disposed ставится под lock, поэтому после начала
// DisposeAsync ни один Increment не проскочит в словарь, который уже
// никто не отправит. Затем ждём фоновую отправку (если есть) и делаем
// последнюю.
//
// Что обычно спрашивают дальше:
//   • Если база лежит долго, _pending растёт. Нужен предел: при
//     переполнении отбрасывать или считать приблизительно.
//   • ConcurrentDictionary с AddOrUpdate без lock: быстрее при высокой
//     конкуренции, но атомарная подмена словаря становится сложнее
//     (Interlocked.Exchange ссылки + аккуратная работа с теми, кто ещё
//     пишет в старый).
//   • Шардирование по ядрам: свой словарь на поток, сбор при отправке.
// ============================================================================

public interface ICounterStore
{
    Task AddBatch(IReadOnlyDictionary<string, long> deltas, CancellationToken cancellationToken);
}

public class ViewCounter : IAsyncDisposable
{
    private readonly ICounterStore _store;
    private readonly int _maxPendingKeys;
    private readonly object _sync = new();
    private readonly SemaphoreSlim _flushLock = new(1, 1);
    private Dictionary<string, long> _pending = new();
    private bool _autoFlushRunning;
    private Task _autoFlush = Task.CompletedTask;
    private bool _disposed;

    public ViewCounter(ICounterStore store, int maxPendingKeys = 1000)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxPendingKeys, 1);
        _store = store;
        _maxPendingKeys = maxPendingKeys;
    }

    public int PendingKeys
    {
        get { lock (_sync) return _pending.Count; }
    }

    public void Increment(string key)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);

        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            _pending[key] = _pending.GetValueOrDefault(key) + 1;

            if (_pending.Count >= _maxPendingKeys && !_autoFlushRunning)
            {
                _autoFlushRunning = true;
                _autoFlush = Task.Run(AutoFlushAsync);
            }
        }
    }

    public async Task FlushAsync(CancellationToken cancellationToken = default)
    {
        await _flushLock.WaitAsync(cancellationToken);
        try
        {
            Dictionary<string, long> snapshot;
            lock (_sync)
            {
                if (_pending.Count == 0)
                    return;
                snapshot = _pending;
                _pending = new Dictionary<string, long>();
            }

            try
            {
                await _store.AddBatch(snapshot, cancellationToken);
            }
            catch
            {
                lock (_sync)
                {
                    foreach (var (key, delta) in snapshot)
                        _pending[key] = _pending.GetValueOrDefault(key) + delta;
                }
                throw;
            }
        }
        finally
        {
            _flushLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        Task autoFlush;
        lock (_sync)
        {
            if (_disposed)
                return;
            _disposed = true;
            autoFlush = _autoFlush;
        }

        await autoFlush; // Никогда не бросает.
        await FlushAsync(CancellationToken.None);
    }

    private async Task AutoFlushAsync()
    {
        try
        {
            await FlushAsync(CancellationToken.None);
        }
        catch (Exception)
        {
            // Данные уже возвращены в _pending и уйдут со следующей пачкой.
            // В реальном коде — лог и метрика.
        }
        finally
        {
            lock (_sync) _autoFlushRunning = false;
        }
    }
}
