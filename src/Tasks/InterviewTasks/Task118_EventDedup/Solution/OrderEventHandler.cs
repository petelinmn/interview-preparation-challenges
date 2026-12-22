namespace Tasks.InterviewTasks.Task118_EventDedup.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 118. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Есть ли у событий версия (или время изменения)? Без неё порядок
//     не восстановить.
//   • Что хуже: дубль уведомления или потерянное уведомление? Обычно
//     потеря хуже — это и есть требование 5.
//   • Обрабатываются ли события одного заказа параллельно? Если да,
//     нужна сериализация по заказу (партиционирование в брокере по
//     OrderId или блокировка по ключу).
//
// Две защиты, и обе нужны:
//   • EventId ловит точный дубль — то же самое событие пришло ещё раз;
//   • Version ловит устаревшие события — пришла версия 2 после версии 3.
//     По EventId они разные, а применять старую версию нельзя: витрина
//     откатится назад.
//
// Порядок шагов. Каждый шаг может упасть, и тогда брокер повторит событие.
//
//   вариант «витрина -> уведомление -> пометка»:
//     упали на уведомлении -> повтор: в витрине уже эта версия -> Stale
//     -> уведомление потеряно навсегда. Плохо.
//
//   вариант «уведомление -> витрина -> пометка» (решение):
//     упали на витрине -> повтор: витрина старая -> уведомим ещё раз
//     -> дубль уведомления. Допустимо по условию.
//     упали на пометке -> повтор: витрина новая -> Stale, без уведомления.
//
// Значит, шаг, который нельзя потерять, делается первым, а шаг, который
// «закрывает» обработку, — последним. Пометка обработанным — последний
// шаг: если пометить раньше, а потом упасть, повтор отбросят как Duplicate,
// и работа не будет сделана.
//
// Stale тоже помечается обработанным: следующий повтор того же события
// отсечётся дешёвой проверкой по EventId, а не чтением витрины.
//
// Что обычно спрашивают дальше:
//   • Как сделать «витрина + пометка» атомарными? Одна транзакция в той же
//     базе: запись в витрину и вставка EventId в таблицу обработанных.
//   • Как сделать уведомление идемпотентным на стороне получателя: ключ
//     (OrderId, Version).
//   • Сколько хранить EventId? Не дольше, чем брокер может повторить
//     событие.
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
    private readonly IOrderViewStore _views;
    private readonly IProcessedEvents _processed;
    private readonly ICustomerNotifier _notifier;

    public OrderEventHandler(IOrderViewStore views, IProcessedEvents processed, ICustomerNotifier notifier)
    {
        ArgumentNullException.ThrowIfNull(views);
        ArgumentNullException.ThrowIfNull(processed);
        ArgumentNullException.ThrowIfNull(notifier);

        _views = views;
        _processed = processed;
        _notifier = notifier;
    }

    public async Task<HandleOutcome> HandleAsync(OrderEvent orderEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(orderEvent);

        if (await _processed.IsProcessed(orderEvent.EventId, cancellationToken))
            return HandleOutcome.Duplicate;

        var current = await _views.Get(orderEvent.OrderId, cancellationToken);
        if (current is not null && current.Version >= orderEvent.Version)
        {
            await _processed.MarkProcessed(orderEvent.EventId, cancellationToken);
            return HandleOutcome.Stale;
        }

        // Сначала то, что нельзя потерять. См. разбор порядка выше.
        if (current is null || current.Status != orderEvent.Status)
            await _notifier.NotifyStatusChanged(orderEvent.OrderId, orderEvent.Status, cancellationToken);

        await _views.Upsert(new OrderView(orderEvent.OrderId, orderEvent.Version, orderEvent.Status), cancellationToken);
        await _processed.MarkProcessed(orderEvent.EventId, cancellationToken);
        return HandleOutcome.Applied;
    }
}
