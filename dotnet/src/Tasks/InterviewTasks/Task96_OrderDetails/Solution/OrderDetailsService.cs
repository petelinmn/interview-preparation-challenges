namespace Tasks.InterviewTasks.Task96_OrderDetails.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 96. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Какие из трёх источников обязательны, а без каких можно показать
//     страницу?
//   • Что показывать, если покупатель удалён?
//   • Есть ли таймауты на внешние сервисы? (Если нет — предложи.)
//
// Граф зависимостей:
//
//     orderId ──> заказ ──> покупатель
//        └──────> доставка
//
// Доставке нужен только orderId, поэтому её запрос стартует сразу.
// Покупатель ждёт заказ. Время метода — max(заказ + покупатель, доставка),
// а не сумма всех трёх. Типичная ошибка — честно написать три await
// подряд: работает, но втрое медленнее.
//
// Задача доставки запускается до того, как известно, есть ли заказ.
// Если заказа нет, её результат никто не ждёт. Если бы она упала,
// исключение осталось бы «ненаблюдаемым» (UnobservedTaskException).
// Поэтому GetStatusSafeAsync перехватывает всё внутри и никогда не бросает.
// Он объявлен async, так что синхронное исключение из GetStatus тоже
// попадает в catch, а не вылетает из первой строки метода.
//
// await у задачи покупателя пробрасывает исходное исключение. Task.WhenAll
// тоже пробросил бы первое исключение, а не AggregateException, но здесь
// он и не нужен: задача доставки не бросает, а ждать её можно после
// покупателя.
//
// Что обычно спрашивают дальше:
//   • Таймаут на доставку: GetStatus(...).WaitAsync(TimeSpan) или токен
//     с CancelAfter. Медленный некритичный сервис не должен тормозить
//     страницу.
//   • Если заказа нет, запрос доставки был лишним. Это осознанный обмен:
//     обычно заказ есть, и выигрыш по времени важнее.
//   • Кэширование покупателей (см. задачу 95).
// ============================================================================

public sealed record Order(long Id, long CustomerId, decimal Total);

public sealed record Customer(long Id, string Name);

public interface IOrderRepository
{
    Task<Order?> GetOrder(long orderId);
}

public interface ICustomerClient
{
    Task<Customer?> GetCustomer(long customerId);
}

public interface IDeliveryClient
{
    Task<string?> GetStatus(long orderId);
}

public sealed record OrderDetails(long OrderId, decimal Total, string CustomerName, string DeliveryStatus);

public class OrderDetailsService
{
    public const string UnknownCustomer = "unknown customer";
    public const string UnknownStatus = "unknown";

    private readonly IOrderRepository _orders;
    private readonly ICustomerClient _customers;
    private readonly IDeliveryClient _delivery;

    public OrderDetailsService(IOrderRepository orders, ICustomerClient customers, IDeliveryClient delivery)
    {
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentNullException.ThrowIfNull(customers);
        ArgumentNullException.ThrowIfNull(delivery);

        _orders = orders;
        _customers = customers;
        _delivery = delivery;
    }

    public async Task<OrderDetails?> GetDetailsAsync(long orderId)
    {
        // Стартует сразу и никогда не бросает.
        var statusTask = GetStatusSafeAsync(orderId);

        var order = await _orders.GetOrder(orderId);
        if (order is null)
            return null;

        var customer = await _customers.GetCustomer(order.CustomerId);
        var status = await statusTask;

        return new OrderDetails(order.Id, order.Total, customer?.Name ?? UnknownCustomer, status);
    }

    private async Task<string> GetStatusSafeAsync(long orderId)
    {
        try
        {
            return await _delivery.GetStatus(orderId) ?? UnknownStatus;
        }
        catch (Exception)
        {
            // Некритичный источник. В реальном коде здесь лог.
            return UnknownStatus;
        }
    }
}
