using System.Collections.Concurrent;

namespace Tasks.InterviewTasks.Task95_UserEnricher.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 95. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру. Хороший кандидат задаёт их до того, как писать код:
//   • Откуда приходят события: параметром, из очереди, по одному или пачкой?
//   • Важен ли порядок отправки?
//   • Потокобезопасен ли IEventSender?
//   • Что делать, если имени нет нигде? А если база упала?
//   • Нужно ли класть в кэш то, что нашли в базе? (В интерфейсе нет Set.)
//   • Сколько событий в пачке и сколько разных пользователей?
//
// Сигнатура. Зависимости асинхронные, значит и метод асинхронный. `void`
// не даёт
// дождаться завершения и поймать ошибку, а `.Result` блокирует поток
// пула и в некоторых контекстах даёт deadlock.
//
// Две фазы.
//   Фаза 1: параллельно ищем имена УНИКАЛЬНЫХ пользователей. Дедупликация
//   превращает 1000 событий с 10 пользователями в 10 поисков, а не 1000.
//   Parallel.ForEachAsync ограничивает число одновременных поисков, чтобы
//   не положить базу. Task.WhenAll на 100 000 задач запустил бы их все
//   разом.
//   Фаза 2: последовательно идём по events и отправляем. Так Send никогда
//   не вызывается параллельно (он не потокобезопасен), и порядок сохраняется
//   без всякой сортировки.
//
// Поиск одного пользователя не бросает исключений, а возвращает результат:
// найдено, не найдено или ошибка. Тогда падение одного пользователя
// не отменяет остальных: Parallel.ForEachAsync при первом исключении
// остановил бы весь цикл.
//
// Ошибка кэша не фатальна: кэш — это оптимизация, база всё равно есть.
// Фильтр `when (!ct.IsCancellationRequested)` нужен, чтобы отмену
// не спутать с ошибкой источника и не записать пользователя в Failed.
//
// Отмена. Интерфейсы не принимают токен, поэтому отменить сам запрос
// нельзя. WaitAsync(ct) перестаёт его ждать: метод сразу бросает
// OperationCanceledException, а запрос доживает сам по себе. В реальном
// коде стоит предложить добавить CancellationToken в интерфейсы.
//
// Словарь имён — ConcurrentDictionary, потому что в фазе 1 в него пишут
// несколько потоков. В фазе 2 он только читается.
//
// Что обычно спрашивают дальше:
//   • Записывать найденное в кэш. Нужен ICacheRepository.Set. Запись
//     лучше не ждать или делать «best effort»: ошибка записи в кэш
//     не должна мешать отправке.
//   • Пакетный запрос: IDbRepository.GetFullNames(ids) вместо N запросов.
//   • Миллион событий, которые нельзя держать в памяти. Обрабатывать
//     пачками или поставить конвейер на Channel<T> (задача 22).
//   • Два одновременных вызова EnrichAsync с одним пользователем дважды
//     идут в базу. Это cache stampede, решение — задача 2.
//   • Повтор при временной ошибке базы — задача 15. Circuit breaker,
//     чтобы не долбить упавшую базу, — задача 19.
//   • Отправлять сразу, а не ждать все имена. Тогда нужен lock вокруг
//     Send и отказ от порядка, либо отдельный поток-отправитель через
//     Channel<T>.
// ============================================================================

public interface ICacheRepository
{
    Task<string?> GetFullName(long userId);
}

public interface IDbRepository
{
    Task<string?> GetFullName(long userId);
}

public interface IEventSender
{
    void Send(UserEvent userEvent);
}

public class UserEvent
{
    public long UserId { get; set; }
    public string? FullName { get; set; }

    public void SetFullName(string fullName)
    {
        FullName = fullName;
    }
}

public sealed record EnrichmentReport(
    int SentCount,
    IReadOnlyList<long> NotFoundUserIds,
    IReadOnlyList<long> FailedUserIds);

public class UserEnricher
{
    private readonly IDbRepository _repository;
    private readonly ICacheRepository _cacheRepository;
    private readonly IEventSender _eventSender;
    private readonly int _maxDegreeOfParallelism;

    public UserEnricher(
        IDbRepository repository,
        ICacheRepository cacheRepository,
        IEventSender eventSender,
        int maxDegreeOfParallelism = 8)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(cacheRepository);
        ArgumentNullException.ThrowIfNull(eventSender);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxDegreeOfParallelism, 1);

        _repository = repository;
        _cacheRepository = cacheRepository;
        _eventSender = eventSender;
        _maxDegreeOfParallelism = maxDegreeOfParallelism;
    }

    public async Task<EnrichmentReport> EnrichAsync(
        IReadOnlyCollection<UserEvent> events,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(events);
        if (events.Any(e => e is null))
            throw new ArgumentException("Events must not contain null.", nameof(events));
        cancellationToken.ThrowIfCancellationRequested();

        // Уникальные id в порядке первого появления (HashSet.Add вернёт false
        // для повтора). Distinct тоже сохраняет порядок на практике, но
        // документация этого не обещает.
        var seen = new HashSet<long>();
        var userIds = events.Select(e => e.UserId).Where(seen.Add).ToList();

        // Фаза 1: параллельный поиск с ограничением.
        var lookups = new ConcurrentDictionary<long, Lookup>();
        var options = new ParallelOptions
        {
            MaxDegreeOfParallelism = _maxDegreeOfParallelism,
            CancellationToken = cancellationToken,
        };
        await Parallel.ForEachAsync(userIds, options, async (userId, ct) =>
        {
            lookups[userId] = await LookupAsync(userId, ct);
        });

        cancellationToken.ThrowIfCancellationRequested();

        // Фаза 2: последовательная отправка в исходном порядке.
        var sent = 0;
        foreach (var userEvent in events)
        {
            var lookup = lookups[userEvent.UserId];
            if (lookup.Status != LookupStatus.Found)
                continue;

            userEvent.SetFullName(lookup.FullName!);
            _eventSender.Send(userEvent);
            sent++;
        }

        return new EnrichmentReport(
            sent,
            userIds.Where(id => lookups[id].Status == LookupStatus.NotFound).ToList(),
            userIds.Where(id => lookups[id].Status == LookupStatus.Failed).ToList());
    }

    private async Task<Lookup> LookupAsync(long userId, CancellationToken ct)
    {
        try
        {
            var cached = await _cacheRepository.GetFullName(userId).WaitAsync(ct);
            if (!string.IsNullOrEmpty(cached))
                return new Lookup(LookupStatus.Found, cached);
        }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            // Кэш недоступен: это не повод терять событие, идём в базу.
            // В реальном коде здесь лог.
        }

        try
        {
            var fromDb = await _repository.GetFullName(userId).WaitAsync(ct);
            return string.IsNullOrEmpty(fromDb)
                ? new Lookup(LookupStatus.NotFound, null)
                : new Lookup(LookupStatus.Found, fromDb);
        }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            return new Lookup(LookupStatus.Failed, null);
        }
    }

    private enum LookupStatus { Found, NotFound, Failed }

    private readonly record struct Lookup(LookupStatus Status, string? FullName);
}
