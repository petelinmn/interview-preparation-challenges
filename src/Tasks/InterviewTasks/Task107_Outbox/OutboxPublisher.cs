namespace Tasks.InterviewTasks.Task107_Outbox;

// ============================================================================
// Задача 107: публикация сообщений из outbox
// ============================================================================
//
// Контекст. Сервис заказов не публикует события в шину напрямую: он пишет
// их в таблицу outbox в той же транзакции, что и сам заказ. Фоновый
// процесс забирает неотправленные сообщения, публикует их и помечает
// отправленными. Подписчикам важен порядок событий одного заказа:
// «оплачен» не может прийти раньше «создан».
//
// Требования:
//   1. Один вызов обрабатывает одну пачку: GetPending(batchSize, ct).
//      Пустая пачка -> отчёт из нулей, MarkPublished не вызывается.
//   2. Сообщения одного AggregateId публикуются строго по одному,
//      в порядке возрастания Id. Репозиторий порядок НЕ гарантирует.
//   3. Разные агрегаты публикуются параллельно, но одновременно
//      обрабатывается не больше maxDegreeOfParallelism агрегатов.
//   4. Ошибка публикации (в том числе синхронная): это сообщение — Failed,
//      все следующие сообщения ЭТОГО агрегата — Skipped, они не
//      публикуются, иначе порядок сломается. Другие агрегаты не страдают.
//   5. В конце MarkPublished вызывается один раз с Id всех успешно
//      опубликованных сообщений, по возрастанию. Если таких нет —
//      не вызывается.
//   6. Отмена: новые публикации не начинаются. Уже опубликованные
//      сообщения всё равно помечаются (MarkPublished с
//      CancellationToken.None), потом метод бросает
//      OperationCanceledException. Отмена — не Failed.
//   7. Ошибка MarkPublished пробрасывается наружу.
//   8. Зависимость null -> ArgumentNullException. batchSize < 1 или
//      maxDegreeOfParallelism < 1 -> ArgumentOutOfRangeException.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Подписчики идемпотентны? Что
//     делать с сообщением, которое падает всегда? Сколько экземпляров
//     публикатора работает одновременно?)
//   • Зачем вообще outbox? Чем плохо «сохранить заказ, потом
//     опубликовать событие»?
//   • Почему после ошибки нельзя публиковать следующие сообщения агрегата?
//   • Что будет, если процесс упадёт между Publish и MarkPublished?
//   • Почему при отмене всё равно нужно вызвать MarkPublished и почему
//     не с тем же токеном?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task107"
//
// Подсказки, если застрянешь (читай по одной):
//   1. GroupBy(AggregateId), внутри группы — OrderBy(Id).
//   2. Parallel.ForEachAsync по группам, внутри — обычный цикл с break.
//   3. Счётчики через Interlocked, Id — в ConcurrentBag или под lock.
//   4. try { ... } catch (OperationCanceledException) when (ct.IsCancellationRequested)
//      { пометить опубликованные; throw; }
// ============================================================================

public sealed record OutboxMessage(long Id, string AggregateId, string Payload);

public interface IOutboxRepository
{
    Task<IReadOnlyList<OutboxMessage>> GetPending(int limit, CancellationToken cancellationToken);

    Task MarkPublished(IReadOnlyCollection<long> ids, CancellationToken cancellationToken);
}

public interface IMessageBus
{
    Task Publish(OutboxMessage message, CancellationToken cancellationToken);
}

public sealed record PublishReport(int Published, int Failed, int Skipped);

public class OutboxPublisher
{
    public OutboxPublisher(IOutboxRepository repository, IMessageBus bus, int batchSize = 100, int maxDegreeOfParallelism = 4)
    {
        throw new NotImplementedException();
    }

    public Task<PublishReport> PublishPendingAsync(CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
