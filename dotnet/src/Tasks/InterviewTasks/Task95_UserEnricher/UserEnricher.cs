namespace Tasks.InterviewTasks.Task95_UserEnricher;

// ============================================================================
// Задача 95: обогащение событий (кэш -> БД -> отправка)
// ============================================================================
//
// Контекст. EnrichAsync получает пачку событий. У каждого заполнен только
// UserId. Для каждого события нужно найти полное имя, записать его через
// SetFullName и отправить событие через IEventSender.
//
// Требования:
//   1. Имя ищется сначала в кэше. Если кэш вернул null или пустую строку,
//      имя ищется в БД. Если кэш вернул имя, в БД не ходим.
//   2. Ошибка кэша (в том числе брошенная синхронно) не роняет обработку:
//      в этом случае имя ищется в БД.
//   3. Каждый уникальный UserId ищется не больше одного раза: один вызов
//      кэша и максимум один вызов БД, даже если событий с этим UserId много.
//   4. Разные пользователи ищутся параллельно, но одновременно выполняется
//      не больше maxDegreeOfParallelism поисков (параметр конструктора).
//   5. Если БД вернула null или пустую строку, события этого пользователя
//      не отправляются, а его UserId попадает в NotFoundUserIds.
//      Если БД бросила исключение, события не отправляются, а UserId
//      попадает в FailedUserIds. Остальные пользователи от этого не страдают.
//   6. IEventSender НЕ потокобезопасен: Send никогда не вызывается из двух
//      потоков одновременно. События отправляются в том же порядке,
//      в каком лежат в events.
//   7. Исключение из Send пробрасывается наружу, следующие события
//      не отправляются.
//   8. NotFoundUserIds и FailedUserIds идут в порядке первого появления
//      UserId в events. SentCount — сколько событий отправлено.
//   9. Отмена: если токен уже отменён, ничего не вызывается и метод бросает
//      OperationCanceledException. Если токен отменили во время работы,
//      метод быстро бросает OperationCanceledException (не дожидаясь
//      зависшей БД) и больше ничего не отправляет.
//  10. events == null -> ArgumentNullException. null среди событий ->
//      ArgumentException, и ни одна зависимость не вызывается.
//      Зависимость null -> ArgumentNullException,
//      maxDegreeOfParallelism < 1 -> ArgumentOutOfRangeException.
//
// Подумай, прежде чем писать:
//   • Какие вопросы ты задал бы интервьюеру, если бы условие дали
//     без требований? Что бы спросил сам, а что предложил бы как решение?
//   • Почему метод асинхронный? Чем здесь плохи `void` и `.Result`?
//   • 1000 событий и 10 разных пользователей: сколько запросов в БД нужно?
//   • Чем опасен Task.WhenAll на 100 000 пользователей без ограничения?
//   • Send синхронный и не потокобезопасный. Где тогда его вызывать?
//   • Интерфейсы не принимают CancellationToken. Как тогда не ждать
//     зависшую БД после отмены?
//   • В ICacheRepository нет метода Set. Что это значит для решения
//     и что бы ты предложил изменить?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task95"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Раздели работу на две фазы: параллельно найти имена всех уникальных
//      пользователей, потом последовательно пройти по events и отправить.
//   2. Parallel.ForEachAsync с ParallelOptions.MaxDegreeOfParallelism.
//   3. Отдельный метод «найти имя одного пользователя», который не бросает,
//      а возвращает результат: найдено, не найдено или ошибка.
//   4. task.WaitAsync(cancellationToken) перестаёт ждать задачу по отмене,
//      даже если сама задача отмену не поддерживает.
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
        throw new NotImplementedException();
    }

    public Task<EnrichmentReport> EnrichAsync(
        IReadOnlyCollection<UserEvent> events,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
