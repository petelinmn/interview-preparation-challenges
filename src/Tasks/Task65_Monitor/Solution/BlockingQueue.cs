namespace Tasks.Task65_Monitor.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 65. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Monitor.Wait(obj) делает три вещи атомарно: отпускает lock, усыпляет поток
// и после пробуждения снова захватывает lock. Thread.Sleep внутри lock держал
// бы замок, и никто не смог бы положить или забрать элемент.
//
// Ожидание всегда в цикле while: после пробуждения условие нужно проверить
// ещё раз. Пока поток просыпался, другой мог успеть забрать элемент
// (конкурирующий потребитель), а само пробуждение может быть «ложным».
//
// Pulse будит ОДИН случайный ожидающий поток. В очереди на одном объекте
// ждут и производители (нет места), и потребители (нет элементов). Pulse мог
// бы разбудить «не того», а нужный остался бы спать навсегда. Поэтому
// PulseAll: проснутся все, и каждый сам проверит своё условие. Для
// продакшена с большим числом потоков лучше два отдельных объекта-условия
// или SemaphoreSlim, но для понимания Monitor такой вариант самый наглядный.
//
// Для TryTake считаем абсолютный дедлайн и после каждого пробуждения
// ожидаем только оставшееся время, иначе «ложные» пробуждения растягивали бы
// общий таймаут.
// ============================================================================

public sealed class BlockingQueue<T>
{
    private readonly Queue<T> _items = new();
    private readonly int _capacity;
    private readonly object _gate = new();

    public BlockingQueue(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        _capacity = capacity;
    }

    public int Count
    {
        get
        {
            lock (_gate) return _items.Count;
        }
    }

    public void Put(T item)
    {
        lock (_gate)
        {
            while (_items.Count >= _capacity)
                Monitor.Wait(_gate);

            _items.Enqueue(item);
            Monitor.PulseAll(_gate);
        }
    }

    public T Take()
    {
        lock (_gate)
        {
            while (_items.Count == 0)
                Monitor.Wait(_gate);

            var item = _items.Dequeue();
            Monitor.PulseAll(_gate);
            return item;
        }
    }

    public bool TryTake(TimeSpan timeout, out T? item)
    {
        var deadline = Environment.TickCount64 + (long)timeout.TotalMilliseconds;

        lock (_gate)
        {
            while (_items.Count == 0)
            {
                var left = deadline - Environment.TickCount64;
                if (left <= 0)
                {
                    item = default;
                    return false;
                }

                Monitor.Wait(_gate, (int)Math.Min(left, int.MaxValue));
            }

            item = _items.Dequeue();
            Monitor.PulseAll(_gate);
            return true;
        }
    }
}
