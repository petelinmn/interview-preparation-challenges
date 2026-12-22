namespace Tasks.InterviewTasks.Task96_OrderDetails;

// ============================================================================
// Задача 96: карточка заказа из трёх источников
// ============================================================================
//
// Контекст. Странице заказа нужна сводка: сумма, имя покупателя и статус
// доставки. Данные лежат в трёх сервисах. Заказ хранится в своей базе,
// покупатель и доставка — во внешних сервисах. Каждый вызов занимает
// заметное время, поэтому делать их строго по очереди нельзя.
//
// Требования:
//   1. GetDetailsAsync(orderId) возвращает OrderDetails или null, если
//      заказа нет. Если заказа нет, покупатель не запрашивается.
//   2. Покупателя можно запросить только после того, как получен заказ:
//      CustomerId лежит в заказе.
//   3. Статус доставки зависит только от orderId. Его запрос стартует сразу,
//      не дожидаясь заказа.
//   4. Покупатель не найден (null) -> CustomerName = UnknownCustomer.
//      Ошибка сервиса покупателей — критичная: исключение пробрасывается
//      наружу как есть (тот же тип, без AggregateException).
//   5. Ошибка сервиса доставки (в том числе брошенная синхронно) или null —
//      не критичны: DeliveryStatus = UnknownStatus.
//   6. Ошибка базы заказов пробрасывается наружу как есть.
//   7. Зависимость null -> ArgumentNullException.
//
// Подумай, прежде чем писать:
//   • Нарисуй, какой вызов от какого зависит. Что можно запустить сразу?
//   • Сколько времени займёт метод, если каждый вызов идёт 100 мс:
//     при последовательных вызовах и при твоём решении?
//   • Что случится с исключением задачи доставки, если заказа нет
//     и её результат никто не ждёт?
//   • Чем await Task.WhenAll(a, b) отличается от await a; await b;,
//     если обе задачи уже запущены?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task96"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Запусти задачу доставки первой строкой и сохрани её в переменную,
//      не дожидаясь результата.
//   2. Оберни вызов доставки в отдельный async-метод с try/catch, который
//      никогда не бросает.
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

    public OrderDetailsService(IOrderRepository orders, ICustomerClient customers, IDeliveryClient delivery)
    {
        throw new NotImplementedException();
    }

    public Task<OrderDetails?> GetDetailsAsync(long orderId)
    {
        throw new NotImplementedException();
    }
}
