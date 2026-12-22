namespace Tasks.InterviewTasks.Task113_HealthChecks;

// ============================================================================
// Задача 113: сводная проверка здоровья сервиса
// ============================================================================
//
// Контекст. Балансировщик раз в несколько секунд дёргает /health. Сервис
// должен проверить свои зависимости (база, кэш, очередь, внешние API)
// и ответить одним статусом. Если ответ долгий, балансировщик сочтёт сервис
// мёртвым, поэтому медленная проверка не должна тормозить весь ответ.
//
// Требования:
//   1. Конструктор принимает список проверок и таймаут на одну проверку.
//      null -> ArgumentNullException, таймаут <= 0 ->
//      ArgumentOutOfRangeException, две проверки с одинаковым Name ->
//      ArgumentException.
//   2. CheckAsync запускает все проверки одновременно.
//   3. Для каждой проверки результат:
//        • Check вернул true -> Healthy;
//        • вернул false или бросил исключение (в том числе синхронно) ->
//          Failed;
//        • не уложилась в таймаут -> TimedOut. Проверка может не слушать
//          токен — ждать её дольше таймаута всё равно нельзя.
//   4. Entries — по одной записи на проверку, в порядке регистрации.
//   5. Общий статус:
//        • все Healthy (или проверок нет) -> Healthy;
//        • хотя бы одна критичная (IsCritical) не Healthy -> Unhealthy;
//        • иначе -> Degraded.
//   6. Отмена вызывающим -> OperationCanceledException (это не TimedOut).
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Какие зависимости критичны? Что
//     делать балансировщику с Degraded? Кэшировать ли результат?)
//   • Сколько займёт CheckAsync, если одна проверка висит вечно?
//   • Как отличить «истёк наш таймаут» от «отменил вызывающий»?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task113"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Отдельный async-метод на одну проверку, который возвращает
//      CheckOutcome и никогда не бросает (кроме отмены вызывающим).
//   2. Связанный токен с CancelAfter(timeout) и WaitAsync(token).
//   3. catch (OperationCanceledException) when
//      (!cancellationToken.IsCancellationRequested) — это наш таймаут.
// ============================================================================

public interface IHealthCheck
{
    string Name { get; }
    bool IsCritical { get; }
    Task<bool> Check(CancellationToken cancellationToken);
}

public enum CheckOutcome
{
    Healthy,
    Failed,
    TimedOut,
}

public enum HealthStatus
{
    Healthy,
    Degraded,
    Unhealthy,
}

public sealed record HealthEntry(string Name, CheckOutcome Outcome);

public sealed record HealthReport(HealthStatus Status, IReadOnlyList<HealthEntry> Entries);

public class HealthAggregator
{
    public HealthAggregator(IEnumerable<IHealthCheck> checks, TimeSpan perCheckTimeout)
    {
        throw new NotImplementedException();
    }

    public Task<HealthReport> CheckAsync(CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
