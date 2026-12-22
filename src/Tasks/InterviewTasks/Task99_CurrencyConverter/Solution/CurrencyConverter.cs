namespace Tasks.InterviewTasks.Task99_CurrencyConverter.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 99. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Насколько свежим должен быть курс? (Это и есть ttl.)
//   • Провайдер лежит, а в кэше устаревший курс — отдавать его или ошибку?
//     (Здесь — ошибку; вариант «stale-while-error» — популярный follow-up.)
//   • Какое округление принято в бизнесе? Банковское или «от нуля»?
//   • Сколько разных пар? (Если миллионы — нужна политика вытеснения.)
//
// Почему не ConcurrentDictionary<пара, decimal>. Проверка «нет в кэше —
// загрузить» не атомарна: 1000 одновременных вызовов увидят пустой кэш
// и сделают 1000 запросов к платному API. Это cache stampede.
//
// Решение: в словаре лежит не курс, а ЗАДАЧА его загрузки. Первый
// вызывающий кладёт задачу, остальные находят её и ждут ту же самую.
// Решение «создать или взять» принимается под lock, поэтому создать
// две загрузки невозможно. Сама загрузка идёт вне lock — под lock нельзя
// делать await и долгие вызовы.
//
// TaskCompletionSource, а не просто вызов async-метода под lock:
//   • запись должна оказаться в словаре ДО того, как загрузка может
//     завершиться (провайдер может ответить синхронно);
//   • RunContinuationsAsynchronously не даёт продолжениям ожидающих
//     выполняться внутри SetResult в потоке загрузки.
//
// Порядок при завершении важен:
//   • успех: сначала выставить ExpiresAt, потом SetResult — тот, кто
//     проснётся, уже увидит свежую запись;
//   • ошибка: сначала удалить запись из словаря, потом SetException —
//     следующий вызов не найдёт упавшую задачу и загрузит заново.
// Удаляем только «свою» запись (сравнение по ссылке): её могли уже
// заменить новой.
//
// Пока загрузка не завершена, ExpiresAt = MaxValue: запись «в процессе»
// никогда не считается устаревшей, иначе медленный провайдер вызывал бы
// повторные загрузки. ttl отсчитывается от момента получения курса.
//
// Отмена. Загрузка общая, поэтому её нельзя привязывать к токену одного
// вызывающего: его отмена сломала бы всех остальных. Провайдер получает
// CancellationToken.None, а каждый вызывающий ждёт через свой
// WaitAsync(ct). В реальной системе загрузку стоит ограничить своим
// таймаутом, чтобы зависший провайдер не держал запись вечно.
//
// decimal, а не double: деньги в двоичной плавающей точке теряют копейки
// (0.1 + 0.2 != 0.3).
//
// Что обычно спрашивают дальше:
//   • Stale-while-revalidate: отдавать устаревший курс сразу и обновлять
//     его в фоне.
//   • Ограничение размера кэша и вытеснение (задача 1 — LRU).
//   • Несколько экземпляров сервиса: общий кэш (Redis) и распределённая
//     блокировка, иначе каждый экземпляр делает свой запрос.
//   • Обобщённый вариант этого кэша — задача 2.
// ============================================================================

public interface IRateProvider
{
    Task<decimal> GetRate(string from, string to, CancellationToken cancellationToken);
}

public class CurrencyConverter
{
    private readonly IRateProvider _provider;
    private readonly TimeSpan _ttl;
    private readonly TimeProvider _time;

    private readonly object _lock = new();
    private readonly Dictionary<(string From, string To), Entry> _entries = new();

    public CurrencyConverter(IRateProvider provider, TimeSpan ttl, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(ttl, TimeSpan.Zero);

        _provider = provider;
        _ttl = ttl;
        _time = timeProvider ?? TimeProvider.System;
    }

    public async Task<decimal> ConvertAsync(decimal amount, string from, string to, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        ArgumentException.ThrowIfNullOrWhiteSpace(from);
        ArgumentException.ThrowIfNullOrWhiteSpace(to);
        cancellationToken.ThrowIfCancellationRequested();

        var key = (from.Trim().ToUpperInvariant(), to.Trim().ToUpperInvariant());
        if (key.Item1 == key.Item2)
            return Round(amount);

        var rate = await GetRateTask(key).WaitAsync(cancellationToken);
        return Round(amount * rate);
    }

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private Task<decimal> GetRateTask((string From, string To) key)
    {
        Entry entry;
        lock (_lock)
        {
            if (_entries.TryGetValue(key, out var existing) && _time.GetUtcNow() < existing.ExpiresAt)
                return existing.Source.Task; // свежий курс или загрузка в процессе

            entry = new Entry();
            _entries[key] = entry;
        }

        // Вне lock: провайдер может работать долго.
        _ = LoadAsync(key, entry);
        return entry.Source.Task;
    }

    private async Task LoadAsync((string From, string To) key, Entry entry)
    {
        try
        {
            var rate = await _provider.GetRate(key.From, key.To, CancellationToken.None);
            if (rate <= 0)
                throw new InvalidOperationException($"Provider returned invalid rate {rate} for {key.From}/{key.To}.");

            lock (_lock)
                entry.ExpiresAt = _time.GetUtcNow() + _ttl;

            entry.Source.SetResult(rate);
        }
        catch (Exception e)
        {
            lock (_lock)
            {
                if (_entries.TryGetValue(key, out var current) && ReferenceEquals(current, entry))
                    _entries.Remove(key);
            }

            entry.Source.SetException(e);
        }
    }

    private sealed class Entry
    {
        public TaskCompletionSource<decimal> Source { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Пока загрузка не завершена — MaxValue: запись «в процессе» не устаревает.</summary>
        public DateTimeOffset ExpiresAt { get; set; } = DateTimeOffset.MaxValue;
    }
}
