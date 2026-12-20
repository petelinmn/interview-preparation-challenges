namespace Tasks.Task16_BankAccount;

// ============================================================================
// Задача 16: банковский счёт и перевод без deadlock
// ============================================================================
//
// Контекст. Со счетами одновременно работают много потоков: пополнения,
// списания, переводы между счетами в обе стороны.
//
// Требования:
//   1. Deposit увеличивает баланс.
//   2. TryWithdraw списывает и возвращает true, только если денег хватает;
//      баланс никогда не уходит в минус.
//   3. Transfer атомарно переводит деньги между счетами; false, если денег
//      не хватает (тогда ничего не меняется).
//   4. Встречные переводы A -> B и B -> A не приводят к deadlock.
//   5. amount <= 0 или initialBalance < 0 -> ArgumentOutOfRangeException;
//      from/to == null -> ArgumentNullException;
//      перевод самому себе -> ArgumentException.
//   6. Id счетов считаем уникальными.
//
// Подумай, прежде чем писать:
//   • Почему "if (Balance >= amount) Balance -= amount;" — гонка?
//   • Почему decimal нельзя изменить через Interlocked?
//   • Что будет, если Transfer(A, B) делает lock(A), lock(B), а параллельный
//     Transfer(B, A) — lock(B), lock(A)?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task16"
//
// Подсказки, если застрянешь (читай по одной):
//   1. У каждого счёта свой объект-замок.
//   2. Захватывай замки всегда в одном порядке, не зависящем от направления
//      перевода.
// ============================================================================

public sealed class BankAccount
{
    public BankAccount(int id, decimal initialBalance = 0)
    {
        throw new NotImplementedException();
    }

    public int Id => throw new NotImplementedException();

    public decimal Balance => throw new NotImplementedException();

    public void Deposit(decimal amount) => throw new NotImplementedException();

    public bool TryWithdraw(decimal amount) => throw new NotImplementedException();

    public static bool Transfer(BankAccount from, BankAccount to, decimal amount) =>
        throw new NotImplementedException();
}
