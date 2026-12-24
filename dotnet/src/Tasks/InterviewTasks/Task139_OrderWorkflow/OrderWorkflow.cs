namespace Tasks.InterviewTasks.Task139_OrderWorkflow;

// ============================================================================
// Задача 139: смена статуса заказа (оптимистичная блокировка)
// ============================================================================
//
// Контекст. Заказ проходит статусы по строгой схеме. Статус меняют разные
// сервисы одновременно: оплата, склад, доставка, отмена пользователем.
//
// Допустимые переходы (всё остальное — недопустимо):
//   New -> Paid | Cancelled
//   Paid -> Packed | Cancelled
//   Packed -> Shipped
//   Shipped -> Delivered
//   Delivered и Cancelled — конечные.
//
// Требования (TransitionAsync):
//   1. Читаем заказ (GetAsync). Нет заказа -> NotFound.
//   2. Если статус уже равен целевому -> AlreadyInState (это не ошибка:
//      повторный вызов безопасен). Хранилище не обновляется.
//   3. Если из текущего статуса в целевой нельзя -> InvalidTransition,
//      Current — текущий статус.
//   4. Иначе TryUpdateAsync(id, target, expectedVersion: версия, которую
//      мы прочитали). Он вернёт false, если заказ успели изменить
//      (версия уже другая). Тогда читаем заказ заново и повторяем проверки
//      с пункта 1.
//   5. Всего не больше maxAttempts вызовов TryUpdateAsync. Если все
//      провалились -> Conflict.
//   6. Applied — переход выполнен. Исключения хранилища пробрасываются.
//      CancellationToken передаётся в хранилище.
//   7. maxAttempts < 1 -> ArgumentOutOfRangeException.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Нужна ли история переходов?
//     Что делать с побочными эффектами — письмо, возврат денег?)
//   • Почему «прочитать, проверить, записать» без версии ломается при двух
//     одновременных запросах? Чем версия лучше блокировки на время запроса?
//   • Почему после неудачи нужно перечитать заказ, а не повторить запись?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task139_"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Таблица допустимых переходов — словарь «статус -> набор статусов».
//   2. Цикл for по попыткам; проверки 1–3 внутри цикла.
// ============================================================================

public enum OrderStatus
{
    New,
    Paid,
    Packed,
    Shipped,
    Delivered,
    Cancelled,
}

public sealed record OrderRecord(long Id, OrderStatus Status, int Version);

public interface IOrderRepository
{
    Task<OrderRecord?> GetAsync(long orderId, CancellationToken ct);

    /// <summary>
    /// Меняет статус, только если текущая версия заказа равна expectedVersion
    /// (и увеличивает версию). false — заказ уже изменили.
    /// </summary>
    Task<bool> TryUpdateAsync(long orderId, OrderStatus newStatus, int expectedVersion, CancellationToken ct);
}

public enum TransitionOutcome
{
    Applied,
    NotFound,
    AlreadyInState,
    InvalidTransition,
    Conflict,
}

public sealed record TransitionResult(TransitionOutcome Outcome, OrderStatus? Current = null);

public class OrderWorkflow
{
    public OrderWorkflow(IOrderRepository repository, int maxAttempts = 3)
    {
        throw new NotImplementedException();
    }

    public Task<TransitionResult> TransitionAsync(
        long orderId, OrderStatus target, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }
}
