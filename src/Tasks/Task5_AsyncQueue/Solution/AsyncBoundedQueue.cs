namespace Tasks.Task5_AsyncQueue.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 5. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Состояние (всё под одним lock'ом):
//   _items     : Queue<T>                  — сами элементы, Count <= capacity;
//   _consumers : LinkedList<TCS<T>>         — ждущие DequeueAsync (бывают только при пустой очереди);
//   _producers : LinkedList<(T, TCS)>       — ждущие EnqueueAsync со своим элементом
//                                             (бывают только при полной очереди).
//
// Ключевые идеи:
//   • Передача "из рук в руки": если есть ждущий консьюмер, Enqueue отдаёт
//     элемент ему напрямую, не кладя в _items. Если есть ждущий продюсер,
//     Dequeue после изъятия элемента сразу переносит элемент продюсера
//     в _items и будит его. Так сохраняется FIFO.
//   • Гонка "отмена vs. выдача" решается тем, что и выдача, и отмена
//     работают под одним lock'ом и проверяют, что узел ещё в списке:
//     кто первый убрал узел из списка, тот и решил его судьбу.
//     Отменённый консьюмер уже удалён из списка — элемент ему не отдадут.
//     Отменённый продюсер удалён из списка — его элемент не перенесут.
//   • RunContinuationsAsynchronously: TrySetResult под lock'ом иначе
//     выполнил бы await-продолжение консьюмера прямо здесь — под нашим
//     lock'ом и в потоке продюсера (дедлоки, неожиданная задержка).
//   • CancellationTokenRegistration освобождаем, когда ожидание закончилось,
//     иначе долгоживущий токен (например, stoppingToken хоста) накопит
//     тысячи регистраций.
//
// Альтернатива: два SemaphoreSlim (свободные места / занятые) + ConcurrentQueue.
// Короче, но сложнее доказать корректность при отмене, и Complete()
// реализуется неудобно (нужно "разбудить" всех ждущих).
// ============================================================================

public sealed class AsyncBoundedQueue<T>
{
    private sealed class Producer(T item)
    {
        public readonly T Item = item;
        public readonly TaskCompletionSource Tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private readonly int _capacity;
    private readonly Queue<T> _items = new();
    private readonly LinkedList<TaskCompletionSource<T>> _consumers = new();
    private readonly LinkedList<Producer> _producers = new();
    private readonly Lock _sync = new();
    private bool _completed;

    public AsyncBoundedQueue(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        _capacity = capacity;
    }

    public int Count
    {
        get { lock (_sync) return _items.Count; }
    }

    public Task EnqueueAsync(T item, CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled(cancellationToken);

        LinkedListNode<Producer> node;
        lock (_sync)
        {
            if (_completed)
                return Task.FromException(CompletedException());

            if (TryEnqueueLocked(item))
                return Task.CompletedTask;

            node = _producers.AddLast(new Producer(item));
        }

        return WaitProducerAsync(node, cancellationToken);
    }

    public Task<T> DequeueAsync(CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled<T>(cancellationToken);

        LinkedListNode<TaskCompletionSource<T>> node;
        lock (_sync)
        {
            if (TryDequeueLocked(out var item))
                return Task.FromResult(item);

            if (_completed)
                return Task.FromException<T>(CompletedException());

            node = _consumers.AddLast(new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously));
        }

        return WaitConsumerAsync(node, cancellationToken);
    }

    public bool TryEnqueue(T item)
    {
        lock (_sync)
            return !_completed && TryEnqueueLocked(item);
    }

    public bool TryDequeue(out T item)
    {
        lock (_sync)
            return TryDequeueLocked(out item);
    }

    public void Complete()
    {
        lock (_sync)
        {
            if (_completed)
                return;
            _completed = true;

            // Ждущие продюсеры: их элементы в очередь не попадут
            foreach (var producer in _producers)
                producer.Tcs.TrySetException(CompletedException());
            _producers.Clear();

            // Ждущие консьюмеры бывают только при пустой очереди -> им больше ничего не придёт
            foreach (var consumer in _consumers)
                consumer.TrySetException(CompletedException());
            _consumers.Clear();
        }
    }

    // ------------------------------------------------------------------ внутреннее

    private bool TryEnqueueLocked(T item)
    {
        // Есть ждущий консьюмер -> отдаём из рук в руки (очередь при этом пуста)
        if (_consumers.First is { } consumer)
        {
            _consumers.RemoveFirst();
            consumer.Value.TrySetResult(item);
            return true;
        }

        if (_items.Count < _capacity)
        {
            _items.Enqueue(item);
            return true;
        }

        return false;
    }

    private bool TryDequeueLocked(out T item)
    {
        if (!_items.TryDequeue(out item!))
            return false;

        // Освободилось место -> переносим элемент первого ждущего продюсера
        if (_producers.First is { } producer)
        {
            _producers.RemoveFirst();
            _items.Enqueue(producer.Value.Item);
            producer.Value.Tcs.TrySetResult();
        }

        return true;
    }

    private async Task WaitProducerAsync(LinkedListNode<Producer> node, CancellationToken ct)
    {
        await using var registration = ct.Register(() =>
        {
            lock (_sync)
            {
                // Узел ещё в списке -> элемент не перенесён, отменяем.
                // Если узла нет — его уже обслужили (или Complete), отмена опоздала.
                if (node.List is null)
                    return;
                _producers.Remove(node);
            }
            node.Value.Tcs.TrySetCanceled(ct);
        });

        await node.Value.Tcs.Task.ConfigureAwait(false);
    }

    private async Task<T> WaitConsumerAsync(LinkedListNode<TaskCompletionSource<T>> node, CancellationToken ct)
    {
        await using var registration = ct.Register(() =>
        {
            lock (_sync)
            {
                if (node.List is null)
                    return;
                _consumers.Remove(node);
            }
            node.Value.TrySetCanceled(ct);
        });

        return await node.Value.Task.ConfigureAwait(false);
    }

    private static InvalidOperationException CompletedException() => new("The queue has been completed.");
}
