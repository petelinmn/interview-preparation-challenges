namespace Tasks.InterviewTasks.Task125_OrderCancellation.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 125. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Можно ли отменить заказ, который склад уже собирает? Обычно для
//     этого есть отдельный статус и запрос на склад.
//   • Возврат полный или частичный (доставка, комиссия)?
//   • Что, если два запроса отмены пришли одновременно? Нужна
//     идемпотентность возврата: ключ — id заказа.
//
// Сначала проверки, потом действия. Switch по статусу собирает все
// правила в одном месте, и видно, что каждый статус учтён.
//
// Окно отмены: now - PaidAt < CancellationWindow. Ровно на границе окна
// отменить уже нельзя. Время берём из TimeProvider, иначе тест на «два
// часа спустя» пришлось бы ждать два часа.
//
// Порядок «возврат -> статус». Если сначала сменить статус, а возврат
// упадёт, заказ будет отменён, а деньги останутся у нас. Покупатель
// увидит «отменён» и не получит денег. В нашем порядке при ошибке
// возврата всё остаётся как было, и покупатель может повторить.
// Обратный риск: возврат прошёл, а SetStatus упал. Тогда повтор вызовет
// Refund ещё раз — поэтому платёжный сервис должен быть идемпотентным
// по orderId. Это стоит сказать вслух.
//
// Чужой заказ — NotFound. Ответ «доступ запрещён» подтверждает, что заказ
// с таким номером существует, и номера можно перебирать.
//
// Письмо — некритичная часть: ошибка ловится и не меняет результат.
//
// Что обычно спрашивают дальше:
//   • Как сделать всё надёжно без распределённой транзакции: outbox
//     или сага (задачи 105 и 107).
//   • Оптимистичная блокировка, чтобы склад не отправил заказ в момент
//     отмены (задача 103).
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

    private readonly IOrderStore _orders;
    private readonly IPayments _payments;
    private readonly ICustomerMailer _mailer;
    private readonly TimeProvider _time;

    public OrderCancellationService(IOrderStore orders, IPayments payments, ICustomerMailer mailer, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentNullException.ThrowIfNull(payments);
        ArgumentNullException.ThrowIfNull(mailer);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _orders = orders;
        _payments = payments;
        _mailer = mailer;
        _time = timeProvider;
    }

    public async Task<CancelResult> CancelAsync(long orderId, long customerId, CancellationToken cancellationToken = default)
    {
        var order = await _orders.Get(orderId, cancellationToken);
        if (order is null || order.CustomerId != customerId)
            return CancelResult.NotFound;

        var refund = false;
        switch (order.Status)
        {
            case OrderStatus.Cancelled:
                return CancelResult.AlreadyCancelled;
            case OrderStatus.Shipped:
            case OrderStatus.Delivered:
                return CancelResult.TooLate;
            case OrderStatus.Created:
                break;
            case OrderStatus.Paid:
                if (order.PaidAt is null || _time.GetUtcNow() - order.PaidAt.Value >= CancellationWindow)
                    return CancelResult.TooLate;
                refund = true;
                break;
            default:
                throw new InvalidOperationException($"Unknown status {order.Status}.");
        }

        if (refund)
            await _payments.Refund(order.Id, order.Total, cancellationToken);

        await _orders.SetStatus(order.Id, OrderStatus.Cancelled, cancellationToken);

        try
        {
            await _mailer.SendCancelled(order.CustomerId, order.Id, cancellationToken);
        }
        catch (Exception)
        {
            // Некритично. В реальном коде — лог.
        }

        return CancelResult.Cancelled;
    }
}
