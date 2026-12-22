namespace Tasks.InterviewTasks.Task118_EventDedup;

// ============================================================================
// Задача 118: обработка событий заказа без дублей
// ============================================================================
//
// Контекст. Сервис заказов публикует события «статус заказа изменился»
// в брокер. Наш сервис строит из них витрину (текущий статус каждого
// заказа) и уведомляет покупателя о смене статуса. Брокер гарантирует
// доставку «хотя бы один раз»: событие может прийти дважды. Порядок тоже
// не гарантирован: версия 3 может прийти раньше версии 2.
//
// Требования:
//   1. HandleAsync(event) возвращает HandleOutcome.
//   2. Событие с этим EventId уже обработано -> Duplicate. Больше ничего
//      не делается.
//   3. В витрине уже есть заказ с Version >= event.Version -> Stale.
//      Витрина не меняется, уведомление не отправляется. Событие
//      помечается обработанным.
//   4. Иначе -> Applied:
//        • если статус изменился (или заказа в витрине ещё не было) —
//          уведомить покупателя;
//        • записать новую версию в витрину;
//        • пометить событие обработанным.
//      Если статус тот же (изменилось что-то другое), уведомления нет.
//   5. Любая ошибка зависимости пробрасывается наружу, и брокер повторит
//      событие. Покупатель должен получить уведомление о каждой смене
//      статуса хотя бы один раз: при повторе после сбоя уведомление
//      не должно потеряться. Повторное уведомление допустимо.
//   6. Зависимость null -> ArgumentNullException, event null -> тоже.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Есть ли у событий версия? Что
//     хуже: дубль уведомления или его потеря?)
//   • Почему нельзя полагаться только на EventId?
//   • Разбери порядок шагов в п.4. Что будет при повторе события, если
//     упасть после записи в витрину, но до уведомления? А если сначала
//     уведомить, а упасть на записи?
//   • Почему пометка «обработано» идёт последней?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task118"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Проверки: дубль по EventId, потом сравнение версий.
//   2. Порядок записи: уведомление, витрина, пометка.
// ============================================================================

public sealed record OrderEvent(Guid EventId, long OrderId, long Version, string Status);

public sealed record OrderView(long OrderId, long Version, string Status);

public interface IOrderViewStore
{
    Task<OrderView?> Get(long orderId, CancellationToken cancellationToken);
    Task Upsert(OrderView view, CancellationToken cancellationToken);
}

public interface IProcessedEvents
{
    Task<bool> IsProcessed(Guid eventId, CancellationToken cancellationToken);
    Task MarkProcessed(Guid eventId, CancellationToken cancellationToken);
}

public interface ICustomerNotifier
{
    Task NotifyStatusChanged(long orderId, string status, CancellationToken cancellationToken);
}

public enum HandleOutcome
{
    Applied,
    Duplicate,
    Stale,
}

public class OrderEventHandler
{
    public OrderEventHandler(IOrderViewStore views, IProcessedEvents processed, ICustomerNotifier notifier)
    {
        throw new NotImplementedException();
    }

    public Task<HandleOutcome> HandleAsync(OrderEvent orderEvent, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
