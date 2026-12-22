namespace Tasks.InterviewTasks.Task114_IdempotentPayments;

// ============================================================================
// Задача 114: идемпотентный платёж
// ============================================================================
//
// Контекст. Мобильное приложение отправляет платёж. Связь плохая: запрос
// дошёл, а ответ потерялся, и приложение повторяет запрос. Деньги не должны
// списаться дважды. Для этого клиент генерирует ключ идемпотентности
// (Idempotency-Key) и шлёт его с каждым повтором.
//
// Требования:
//   1. PayAsync(request) возвращает PaymentResult.
//      IdempotencyKey или AccountId пустые -> ArgumentException,
//      Amount <= 0 -> ArgumentOutOfRangeException.
//   2. Ключа нет в хранилище -> списание через шлюз (ключ передаётся
//      и в шлюз), сохранение результата, Charged с PaymentId.
//   3. Ключ уже есть, и счёт с суммой совпадают -> Replayed с сохранённым
//      PaymentId. Шлюз не вызывается.
//   4. Ключ уже есть, но счёт или сумма другие -> KeyReused, PaymentId null.
//      Шлюз не вызывается.
//   5. Одновременные запросы с одним ключом (повтор пришёл, пока первый
//      ещё идёт): шлюз вызывается один раз. Остальные дожидаются первого
//      и отвечают по правилам 3–4.
//   6. Запросы с разными ключами друг друга не ждут.
//   7. Ошибка шлюза пробрасывается, в хранилище ничего не пишется.
//      Следующий запрос с тем же ключом снова пробует списать.
//   8. Отмена во время ожидания чужого запроса -> OperationCanceledException.
//   9. Ничего не копится в памяти после завершения запросов
//      (InFlightKeys == 0).
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Сколько хранить ключи? Серверов
//     несколько? Что, если шлюз списал, а сохранить не удалось?)
//   • Почему сравниваем ещё и содержимое запроса, а не только ключ?
//   • Где гонка, если сделать просто «прочитать хранилище, если пусто —
//     списать»?
//   • Зачем передавать ключ в сам шлюз?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task114"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Нужен lock по ключу: один SemaphoreSlim на ключ, в словаре.
//   2. Вместе с семафором храни счётчик пользователей и удаляй запись,
//      когда он дошёл до нуля.
//   3. Внутри lock: прочитать хранилище, решить, при необходимости
//      списать и сохранить.
// ============================================================================

public sealed record PaymentRequest(string IdempotencyKey, string AccountId, decimal Amount);

public sealed record StoredPayment(string AccountId, decimal Amount, string PaymentId);

public interface IPaymentGateway
{
    /// <summary>Списывает деньги и возвращает id платежа.</summary>
    Task<string> Charge(string idempotencyKey, string accountId, decimal amount, CancellationToken cancellationToken);
}

public interface IIdempotencyStore
{
    Task<StoredPayment?> Get(string idempotencyKey, CancellationToken cancellationToken);
    Task Save(string idempotencyKey, StoredPayment payment, CancellationToken cancellationToken);
}

public enum PaymentStatus
{
    Charged,
    Replayed,
    KeyReused,
}

public sealed record PaymentResult(PaymentStatus Status, string? PaymentId);

public class PaymentService
{
    public PaymentService(IPaymentGateway gateway, IIdempotencyStore store)
    {
        throw new NotImplementedException();
    }

    public int InFlightKeys => throw new NotImplementedException();

    public Task<PaymentResult> PayAsync(PaymentRequest request, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
