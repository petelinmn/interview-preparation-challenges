namespace Tasks.InterviewTasks.Task139_OrderWorkflow.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 139. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Побочные эффекты (письмо, возврат) должны идти после успешного
//     Applied и быть идемпотентными: AlreadyInState даёт безопасный повтор.
//   • Нужен ли журнал переходов? Тогда обновление статуса и запись журнала
//     — в одной транзакции.
//
// Разбор.
//   • Оптимистичная блокировка. Мы не держим блокировку, пока думаем.
//     Читаем заказ вместе с версией, а записываем «обнови, если версия всё
//     ещё такая» (UPDATE ... WHERE id = @id AND version = @v). Если за это
//     время заказ изменили, обновление затронет 0 строк, и мы узнаем об
//     этом без блокировок.
//   • Перечитывание. Проигранная гонка означает, что наша картина мира
//     устарела: возможно, заказ уже отменили или уже оплатили то же самое.
//     Поэтому после неудачи проверки выполняются заново по свежим данным,
//     а не повторяется запись вслепую.
//   • AlreadyInState. Повторный вызов с тем же результатом — успех для
//     клиента: так безопасны ретраи на стороне вызывающего.
//   • Лимит попыток защищает от бесконечного цикла при постоянной конкуренции.
//
// Что обычно спрашивают дальше:
//   • Пессимистичная блокировка (SELECT ... FOR UPDATE): когда она лучше?
//   • Как распространять событие «заказ оплачен» (outbox, задача 107)?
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
    private static readonly Dictionary<OrderStatus, OrderStatus[]> Allowed = new()
    {
        [OrderStatus.New] = [OrderStatus.Paid, OrderStatus.Cancelled],
        [OrderStatus.Paid] = [OrderStatus.Packed, OrderStatus.Cancelled],
        [OrderStatus.Packed] = [OrderStatus.Shipped],
        [OrderStatus.Shipped] = [OrderStatus.Delivered],
        [OrderStatus.Delivered] = [],
        [OrderStatus.Cancelled] = [],
    };

    private readonly IOrderRepository _repository;
    private readonly int _maxAttempts;

    public OrderWorkflow(IOrderRepository repository, int maxAttempts = 3)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        ArgumentOutOfRangeException.ThrowIfLessThan(maxAttempts, 1);
        _maxAttempts = maxAttempts;
    }

    public async Task<TransitionResult> TransitionAsync(
        long orderId, OrderStatus target, CancellationToken ct = default)
    {
        for (var attempt = 0; attempt < _maxAttempts; attempt++)
        {
            var order = await _repository.GetAsync(orderId, ct);
            if (order is null)
                return new TransitionResult(TransitionOutcome.NotFound);
            if (order.Status == target)
                return new TransitionResult(TransitionOutcome.AlreadyInState, order.Status);
            if (!Allowed[order.Status].Contains(target))
                return new TransitionResult(TransitionOutcome.InvalidTransition, order.Status);

            if (await _repository.TryUpdateAsync(orderId, target, order.Version, ct))
                return new TransitionResult(TransitionOutcome.Applied, target);
            // кто-то успел изменить заказ: перечитываем и проверяем заново
        }

        return new TransitionResult(TransitionOutcome.Conflict);
    }
}
