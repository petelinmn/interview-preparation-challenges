namespace Tasks.InterviewTasks.Task105_OrderSaga.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 105. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Что делать, если компенсация так и не прошла? (Лог + ручной разбор
//     или фоновый повтор.)
//   • Идемпотентны ли Charge и Refund? Можно ли их безопасно повторять?
//   • Что если процесс упадёт посреди саги? (Тогда компенсации в памяти
//     не помогут — нужно сохранять состояние саги.)
//
// Почему не TransactionScope. Транзакция работает в пределах одной базы
// (или с распределённым координатором, который в микросервисах обычно
// недоступен). Склад, платежи и доставка — разные сервисы со своими
// базами. Отменить можно только явной обратной операцией.
//
// Обратный порядок компенсаций — как стек: последний сделанный шаг
// отменяется первым. Деньги возвращаем до снятия резерва: если Refund
// не прошёл, товар ещё за клиентом, и разбираться проще.
//
// `throw;` внутри catch пробрасывает исходное исключение с исходным
// стеком. Ошибку компенсации нельзя отдать наружу вместо исходной:
// вызывающий увидит «не удалось вернуть деньги» и не узнает, почему
// вообще не оформился заказ. Ошибка компенсации идёт в лог — это
// отдельная проблема, её разбирают отдельно.
//
// Компенсации не должны прерывать друг друга: если Refund упал,
// резерв всё равно нужно снять. Поэтому каждая обёрнута в свой try.
//
// Таймаут — самый неприятный случай. Charge упал по таймауту, а деньги
// могли списаться. Мы считаем шаг невыполненным и Refund не вызываем.
// В реальной системе нужен идемпотентный ключ (orderId) у платежей и
// проверка статуса платежа перед компенсацией.
//
// Что обычно спрашивают дальше:
//   • Сохранение состояния саги в базе и восстановление после рестарта.
//   • Оркестрация (как здесь) против хореографии (сервисы реагируют
//     на события друг друга).
//   • Outbox для надёжной отправки команд (задача 107).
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
    private const int CompensationAttempts = 2;

    private readonly IInventoryService _inventory;
    private readonly IPaymentService _payments;
    private readonly IShippingService _shipping;
    private readonly ISagaLog _log;

    public OrderPlacementService(
        IInventoryService inventory,
        IPaymentService payments,
        IShippingService shipping,
        ISagaLog log)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(payments);
        ArgumentNullException.ThrowIfNull(shipping);
        ArgumentNullException.ThrowIfNull(log);

        _inventory = inventory;
        _payments = payments;
        _shipping = shipping;
        _log = log;
    }

    public async Task<PlacedOrder> PlaceAsync(long orderId, decimal amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);

        string? reservationId = null;
        string? paymentId = null;
        try
        {
            reservationId = await _inventory.Reserve(orderId);
            paymentId = await _payments.Charge(orderId, amount);
            var shipmentId = await _shipping.CreateShipment(orderId);

            return new PlacedOrder(reservationId, paymentId, shipmentId);
        }
        catch
        {
            if (paymentId is not null)
                await CompensateAsync(CompensationSteps.Refund, () => _payments.Refund(paymentId));
            if (reservationId is not null)
                await CompensateAsync(CompensationSteps.Release, () => _inventory.Release(reservationId));

            throw; // исходное исключение шага
        }
    }

    private async Task CompensateAsync(string step, Func<Task> compensation)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await compensation();
                return;
            }
            catch (Exception e) when (attempt >= CompensationAttempts)
            {
                _log.CompensationFailed(step, e);
                return;
            }
            catch (Exception)
            {
                // Повторим ещё раз.
            }
        }
    }
}
