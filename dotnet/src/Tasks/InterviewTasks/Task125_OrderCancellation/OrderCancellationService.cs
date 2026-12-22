namespace Tasks.InterviewTasks.Task125_OrderCancellation;

// ============================================================================
// Задача 125: отмена заказа покупателем
// ============================================================================
//
// Контекст. Покупатель нажимает «Отменить заказ». Отменить можно не всякий
// заказ и не всегда: собранный и отправленный уже не отменить, а оплаченный
// надо вернуть деньгами. Сообщение покупателю — приятное дополнение, без
// него отмена всё равно должна пройти.
//
// Требования:
//   1. CancelAsync(orderId, customerId) возвращает CancelResult.
//   2. Заказа нет -> NotFound. Заказ чужой (CustomerId не совпадает) —
//      тоже NotFound: нельзя подсказывать, что такой заказ существует.
//   3. Уже Cancelled -> AlreadyCancelled, ничего не делается.
//   4. Shipped или Delivered -> TooLate.
//   5. Created можно отменить всегда. Paid — только в течение
//      CancellationWindow от PaidAt (now - PaidAt < CancellationWindow),
//      иначе TooLate.
//   6. Отмена оплаченного заказа: сначала возврат денег (Refund на Total),
//      потом смена статуса. Если возврат упал — статус не меняется,
//      исключение летит наружу. У неоплаченного заказа Refund не вызывается.
//   7. Статус меняется через SetStatus(orderId, Cancelled).
//   8. После смены статуса — письмо покупателю. Ошибка письма не ломает
//      результат: Cancelled.
//   9. Время — только из TimeProvider. Зависимость null ->
//      ArgumentNullException.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Что, если склад уже начал
//     сборку? Частичный возврат? Кто платит за доставку?)
//   • Почему возврат идёт раньше смены статуса? Что будет в обратном
//     порядке, если возврат упадёт?
//   • Почему чужой заказ — NotFound, а не Forbidden?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task125"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Сначала все проверки (switch по статусу), потом действия.
//   2. Письмо — в try/catch, как в задаче 100.
// ============================================================================

public enum OrderStatus
{
    Created,
    Paid,
    Shipped,
    Delivered,
    Cancelled,
}

public sealed record Order(long Id, long CustomerId, OrderStatus Status, decimal Total, DateTimeOffset? PaidAt);

public interface IOrderStore
{
    Task<Order?> Get(long orderId, CancellationToken cancellationToken);
    Task SetStatus(long orderId, OrderStatus status, CancellationToken cancellationToken);
}

public interface IPayments
{
    Task Refund(long orderId, decimal amount, CancellationToken cancellationToken);
}

public interface ICustomerMailer
{
    Task SendCancelled(long customerId, long orderId, CancellationToken cancellationToken);
}

public enum CancelResult
{
    Cancelled,
    NotFound,
    AlreadyCancelled,
    TooLate,
}

public class OrderCancellationService
{
    public static readonly TimeSpan CancellationWindow = TimeSpan.FromHours(2);

    public OrderCancellationService(IOrderStore orders, IPayments payments, ICustomerMailer mailer, TimeProvider timeProvider)
    {
        throw new NotImplementedException();
    }

    public Task<CancelResult> CancelAsync(long orderId, long customerId, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
