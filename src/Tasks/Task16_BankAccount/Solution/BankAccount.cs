namespace Tasks.Task16_BankAccount.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 16. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// "Проверить, потом списать" без lock'а: два потока видят баланс 100, оба
// списывают по 100 — баланс -100. Проверка и изменение должны быть под одним
// замком.
//
// decimal занимает 128 бит: Interlocked с ним не работает, и даже простое
// чтение не атомарно. Поэтому Balance тоже читается под lock'ом.
//
// Deadlock: каждый поток держит один замок и ждёт второй, который держит
// другой. Лечится единым порядком захвата — здесь по Id. Тогда цикл ожидания
// невозможен.
//
// Один общий static lock на все счета тоже корректен, но переводы между
// разными парами счетов перестают идти параллельно.
// ============================================================================

public sealed class BankAccount
{
    private readonly Lock _lock = new();
    private decimal _balance;

    public BankAccount(int id, decimal initialBalance = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(initialBalance);
        Id = id;
        _balance = initialBalance;
    }

    public int Id { get; }

    public decimal Balance
    {
        get { lock (_lock) return _balance; }
    }

    public void Deposit(decimal amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        lock (_lock) _balance += amount;
    }

    public bool TryWithdraw(decimal amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        lock (_lock)
        {
            if (_balance < amount) return false;
            _balance -= amount;
            return true;
        }
    }

    public static bool Transfer(BankAccount from, BankAccount to, decimal amount)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        if (ReferenceEquals(from, to))
            throw new ArgumentException("Cannot transfer to the same account.", nameof(to));

        var (first, second) = from.Id < to.Id ? (from, to) : (to, from);

        lock (first._lock)
        lock (second._lock)
        {
            if (from._balance < amount) return false;
            from._balance -= amount;
            to._balance += amount;
            return true;
        }
    }
}
