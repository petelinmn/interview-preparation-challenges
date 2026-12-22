namespace Tasks.InterviewTasks.Task105_OrderSaga;

// ============================================================================
// Задача 105: оформление заказа через три сервиса (сага)
// ============================================================================
//
// Контекст. Оформление заказа — три шага в трёх разных сервисах: резерв
// товара на складе, списание денег и создание доставки. Общей транзакции
// между сервисами нет. Если шаг упал, уже сделанные шаги нужно отменить
// явно: снять резерв, вернуть деньги. Это называется компенсацией.
//
// Требования:
//   1. Шаги выполняются строго по порядку: Reserve -> Charge ->
//      CreateShipment. Следующий шаг не начинается, пока не завершён
//      предыдущий.
//   2. Если шаг упал (в том числе синхронно), уже выполненные шаги
//      компенсируются в обратном порядке: сначала Refund (если деньги
//      списаны), потом Release (если товар зарезервирован). Упавший шаг
//      не компенсируется: он не выполнен.
//   3. После компенсаций пробрасывается ИСХОДНОЕ исключение шага (тот же
//      объект), а не ошибка компенсации.
//   4. Каждая компенсация пробуется до двух раз. Если обе попытки упали,
//      вызывается ISagaLog.CompensationFailed(имя, последняя ошибка),
//      и остальные компенсации всё равно выполняются.
//      Имена: CompensationSteps.Refund и CompensationSteps.Release.
//   5. Успех -> PlacedOrder с идентификаторами всех трёх шагов.
//      Компенсации не вызываются.
//   6. amount <= 0 -> ArgumentOutOfRangeException до любых вызовов.
//      Зависимость null -> ArgumentNullException.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Что делать, если компенсация так
//     и не прошла? Можно ли повторять Charge? Что если процесс упадёт
//     посреди саги?)
//   • Почему нельзя просто обернуть всё в TransactionScope?
//   • Почему ошибку компенсации нельзя пробросить вместо исходной?
//   • Что будет, если Charge упал по таймауту, а деньги на самом деле
//     списались?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task105"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Храни результаты шагов в локальных переменных (string?), по ним
//      видно, что компенсировать.
//   2. try { ... } catch { await CompensateAsync(...); throw; } —
//      `throw;` сохраняет исключение и его стек.
//   3. Отдельный метод «выполнить компенсацию с повтором и логом».
// ============================================================================

public interface IInventoryService
{
    Task<string> Reserve(long orderId);

    Task Release(string reservationId);
}

public interface IPaymentService
{
    Task<string> Charge(long orderId, decimal amount);

    Task Refund(string paymentId);
}

public interface IShippingService
{
    Task<string> CreateShipment(long orderId);
}

public interface ISagaLog
{
    void CompensationFailed(string step, Exception error);
}

public static class CompensationSteps
{
    public const string Refund = "Refund";
    public const string Release = "Release";
}

public sealed record PlacedOrder(string ReservationId, string PaymentId, string ShipmentId);

public class OrderPlacementService
{
    public OrderPlacementService(
        IInventoryService inventory,
        IPaymentService payments,
        IShippingService shipping,
        ISagaLog log)
    {
        throw new NotImplementedException();
    }

    public Task<PlacedOrder> PlaceAsync(long orderId, decimal amount)
    {
        throw new NotImplementedException();
    }
}
