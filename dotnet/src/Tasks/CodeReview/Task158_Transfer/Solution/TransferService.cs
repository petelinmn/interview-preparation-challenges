namespace Tasks.CodeReview.Task158_Transfer.Solution;

// Замечания к исходному коду:
//   1. Отрицательная сумма переводит деньги в обратную сторону.
//   2. from == to: второй Set перезаписывает первый, деньги «печатаются».
//   3. Read-modify-write без синхронизации: потерянные обновления.
//   4. Повтор запроса списывает деньги ещё раз.
//   5. Сбой между двумя Set теряет деньги.
//
// В настоящей системе это одна транзакция БД с блокировкой строк и
// уникальным ключом по requestId. Здесь хранилище транзакций не даёт,
// поэтому замок в памяти и компенсация.

public interface IAccounts
{
    Task<decimal> GetBalanceAsync(string account);

    Task SetBalanceAsync(string account, decimal balance);
}

public sealed class TransferService(IAccounts accounts)
{
    private readonly SemaphoreSlim _lock = new(1, 1);
    private readonly HashSet<Guid> _done = [];

    public async Task<bool> TransferAsync(Guid requestId, string from, string to, decimal amount)
    {
        if (amount <= 0 || from == to)
            return false;

        await _lock.WaitAsync();
        try
        {
            if (_done.Contains(requestId))
                return true;

            var fromBalance = await accounts.GetBalanceAsync(from);
            var toBalance = await accounts.GetBalanceAsync(to);
            if (fromBalance < amount)
                return false;

            await accounts.SetBalanceAsync(from, fromBalance - amount);
            try
            {
                await accounts.SetBalanceAsync(to, toBalance + amount);
            }
            catch
            {
                await accounts.SetBalanceAsync(from, fromBalance);
                throw;
            }

            _done.Add(requestId);
            return true;
        }
        finally
        {
            _lock.Release();
        }
    }
}
