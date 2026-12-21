namespace Tasks.Task70_ReadWriteLock.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 70. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// ReaderWriterLockSlim даёт три режима:
//   • Read             — сколько угодно читателей одновременно;
//   • Write            — один писатель, читателей в этот момент нет;
//   • UpgradeableRead  — читатель, который МОЖЕТ позже стать писателем.
//                        Одновременно такой режим держит только один поток
//                        (иначе два «апгрейда» заблокировали бы друг друга),
//                        но обычные читатели ему не мешают.
//
// GetOrAdd: «проверил под Read, не нашёл, взял Write» — гонка: между
// отпусканием Read и взятием Write другой поток успеет вставить значение, и
// factory выполнится дважды. Нельзя и повышать Read до Write — это
// взаимная блокировка. Для этого и существует UpgradeableRead: проверяем
// под ним, при необходимости поднимаем до Write, внутри которого только
// вставка. Фабрика работает под UpgradeableRead: читатели не страдают,
// а второй GetOrAdd честно ждёт и затем находит уже готовое значение.
//
// Блокировки всегда освобождаются в finally: исключение из factory иначе
// навсегда оставило бы хранилище занятым.
//
// Рекурсия запрещена по умолчанию (LockRecursionPolicy.NoRecursion):
// вызов Store.Set из factory бросит LockRecursionException, и это хорошо:
// такой код легко приводит к deadlock.
//
// Когда лучше обычный lock: если операции под замком очень короткие (как тут),
// накладные расходы RWLS могут превысить выигрыш от параллельного чтения.
// Он окупается при долгих операциях чтения и соотношении чтений к записям
// хотя бы 10:1. Для словаря же часто хватает ConcurrentDictionary.
// ============================================================================

public sealed class ReadMostlyStore<TKey, TValue> : IDisposable where TKey : notnull
{
    private readonly Dictionary<TKey, TValue> _items = new();
    private readonly ReaderWriterLockSlim _lock = new(LockRecursionPolicy.NoRecursion);

    public int Count
    {
        get
        {
            _lock.EnterReadLock();
            try
            {
                return _items.Count;
            }
            finally
            {
                _lock.ExitReadLock();
            }
        }
    }

    public bool TryGet(TKey key, out TValue? value)
    {
        _lock.EnterReadLock();
        try
        {
            return _items.TryGetValue(key, out value);
        }
        finally
        {
            _lock.ExitReadLock();
        }
    }

    public void Set(TKey key, TValue value)
    {
        _lock.EnterWriteLock();
        try
        {
            _items[key] = value;
        }
        finally
        {
            _lock.ExitWriteLock();
        }
    }

    public bool Remove(TKey key)
    {
        _lock.EnterWriteLock();
        try
        {
            return _items.Remove(key);
        }
        finally
        {
            _lock.ExitWriteLock();
        }
    }

    public TValue GetOrAdd(TKey key, Func<TKey, TValue> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);

        _lock.EnterUpgradeableReadLock();
        try
        {
            if (_items.TryGetValue(key, out var existing))
                return existing;

            var created = factory(key);

            _lock.EnterWriteLock();
            try
            {
                _items[key] = created;
            }
            finally
            {
                _lock.ExitWriteLock();
            }

            return created;
        }
        finally
        {
            _lock.ExitUpgradeableReadLock();
        }
    }

    public Dictionary<TKey, TValue> Snapshot()
    {
        _lock.EnterReadLock();
        try
        {
            return new Dictionary<TKey, TValue>(_items);
        }
        finally
        {
            _lock.ExitReadLock();
        }
    }

    public void Dispose() => _lock.Dispose();
}
