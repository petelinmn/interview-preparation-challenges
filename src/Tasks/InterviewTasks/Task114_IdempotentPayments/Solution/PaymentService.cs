namespace Tasks.InterviewTasks.Task114_IdempotentPayments.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 114. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Сколько хранить ключи? Обычно сутки: повторы приходят в течение
//     минут, хранить вечно не нужно.
//   • Серверов несколько? Тогда lock в памяти не спасёт: повтор может
//     попасть на другой сервер. Нужна уникальная запись в базе
//     (INSERT ключа со статусом «в работе») или распределённая блокировка.
//   • Что, если шлюз списал деньги, а Save упал? Ключ передаётся в шлюз
//     именно для этого: шлюз сам не спишет второй раз по тому же ключу.
//
// Гонка без блокировки:
//
//   запрос A: Get -> null              запрос B: Get -> null
//   запрос A: Charge                   запрос B: Charge   <- двойное списание
//
// Поэтому «прочитать — решить — списать — сохранить» должно идти под
// одной блокировкой на ключ. Общая блокировка на весь сервис выстроила бы
// все платежи в одну очередь, поэтому lock свой на каждый ключ.
//
// Блокировка по ключу. В словаре на ключ лежит SemaphoreSlim(1) и счётчик
// тех, кто его держит или ждёт. Словарь меняется под обычным lock (там
// только операции с памятью), а ждём семафор уже вне lock, через
// WaitAsync(cancellationToken). Последний ушедший удаляет запись,
// иначе словарь рос бы на каждый платёж.
//
// Сравнение содержимого. Если ключ совпал, а сумма другая, это не повтор,
// а ошибка клиента (переиспользовал ключ). Молча вернуть старый результат
// опасно: клиент решит, что прошёл новый платёж. Stripe в таком случае
// отвечает 422.
//
// Ошибка шлюза ничего не сохраняет. Ждущий запрос с тем же ключом войдёт
// в блокировку, увидит пустое хранилище и попробует сам. Это правильно:
// ошибка — не результат, и повтор для того и нужен.
//
// Что обычно спрашивают дальше:
//   • Распределённый вариант: запись «в работе» с уникальным индексом,
//     второй запрос получает 409 «ещё обрабатывается».
//   • TTL ключей и их чистка.
//   • Хранить весь ответ (код, тело), а не только PaymentId.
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
    private sealed class KeyLock
    {
        public readonly SemaphoreSlim Semaphore = new(1, 1);
        public int Users;
    }

    private readonly IPaymentGateway _gateway;
    private readonly IIdempotencyStore _store;
    private readonly Dictionary<string, KeyLock> _locks = new();

    public PaymentService(IPaymentGateway gateway, IIdempotencyStore store)
    {
        ArgumentNullException.ThrowIfNull(gateway);
        ArgumentNullException.ThrowIfNull(store);
        _gateway = gateway;
        _store = store;
    }

    public int InFlightKeys
    {
        get { lock (_locks) return _locks.Count; }
    }

    public async Task<PaymentResult> PayAsync(PaymentRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.IdempotencyKey))
            throw new ArgumentException("Idempotency key is required.", nameof(request));
        if (string.IsNullOrWhiteSpace(request.AccountId))
            throw new ArgumentException("Account is required.", nameof(request));
        if (request.Amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(request), "Amount must be positive.");

        var key = request.IdempotencyKey;
        var keyLock = Acquire(key);
        try
        {
            await keyLock.Semaphore.WaitAsync(cancellationToken);
            try
            {
                return await PayUnderLockAsync(request, cancellationToken);
            }
            finally
            {
                keyLock.Semaphore.Release();
            }
        }
        finally
        {
            ReleaseUser(key, keyLock);
        }
    }

    private async Task<PaymentResult> PayUnderLockAsync(PaymentRequest request, CancellationToken cancellationToken)
    {
        var existing = await _store.Get(request.IdempotencyKey, cancellationToken);
        if (existing is not null)
        {
            return existing.AccountId == request.AccountId && existing.Amount == request.Amount
                ? new PaymentResult(PaymentStatus.Replayed, existing.PaymentId)
                : new PaymentResult(PaymentStatus.KeyReused, null);
        }

        var paymentId = await _gateway.Charge(request.IdempotencyKey, request.AccountId, request.Amount, cancellationToken);
        await _store.Save(request.IdempotencyKey, new StoredPayment(request.AccountId, request.Amount, paymentId), cancellationToken);
        return new PaymentResult(PaymentStatus.Charged, paymentId);
    }

    private KeyLock Acquire(string key)
    {
        lock (_locks)
        {
            if (!_locks.TryGetValue(key, out var keyLock))
                _locks[key] = keyLock = new KeyLock();
            keyLock.Users++;
            return keyLock;
        }
    }

    private void ReleaseUser(string key, KeyLock keyLock)
    {
        lock (_locks)
        {
            if (--keyLock.Users == 0)
                _locks.Remove(key);
        }
    }
}
