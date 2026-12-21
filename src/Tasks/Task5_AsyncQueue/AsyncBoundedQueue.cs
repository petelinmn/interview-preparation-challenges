namespace Tasks.Task5_AsyncQueue;

// ============================================================================
// Задача 5: асинхронная ограниченная очередь (producer / consumer)
// ============================================================================
//
// Контекст. Фоновый сервис принимает события из HTTP-эндпоинта и пишет их
// в БД пачками. Между ними нужна очередь: продюсеры (запросы) кладут,
// консьюмер (BackgroundService) забирает. Если БД тормозит, очередь не
// должна расти бесконечно — продюсеры должны ЖДАТЬ (backpressure).
// Ожидание — асинхронное: потоки пула блокировать нельзя.
//
// Требования:
//   1. FIFO: элементы выходят в том порядке, в котором вошли.
//   2. В очереди не больше capacity элементов.
//      capacity <= 0 -> ArgumentOutOfRangeException.
//   3. EnqueueAsync: если есть место — кладёт сразу (задача уже завершена);
//      если очередь полна — асинхронно ждёт освобождения места.
//      Ожидающие продюсеры обслуживаются в порядке очереди (FIFO).
//   4. DequeueAsync: если есть элемент — отдаёт сразу; если пусто — ждёт.
//      Ожидающие консьюмеры тоже обслуживаются по порядку.
//   5. TryEnqueue / TryDequeue — неблокирующие версии (false, если нельзя).
//   6. Отмена (CancellationToken):
//        • уже отменённый токен -> сразу OperationCanceledException,
//          без побочных эффектов;
//        • отменённый ЖДУЩИЙ EnqueueAsync не должен положить элемент — никогда;
//        • отменённый ЖДУЩИЙ DequeueAsync не должен "съесть" элемент:
//          элемент, пришедший после отмены, достаётся следующему консьюмеру.
//   7. Complete() — "продюсеров больше не будет":
//        • после него EnqueueAsync -> InvalidOperationException, TryEnqueue -> false;
//        • ждущие EnqueueAsync -> InvalidOperationException (их элементы не попадают в очередь);
//        • оставшиеся элементы можно дочитать; когда очередь пуста —
//          DequeueAsync -> InvalidOperationException (и ждущие тоже);
//        • повторный Complete() ничего не делает.
//   8. Count — текущее число элементов в очереди.
//   9. Продолжения ожидающих НЕ выполняются синхронно внутри вызова другой
//      стороны: TryEnqueue не должен "застрять", выполняя код консьюмера.
//  10. Потокобезопасность: много продюсеров и консьюмеров одновременно.
//
// Нельзя использовать Channel<T>, BlockingCollection<T>, Dataflow.
// SemaphoreSlim, TaskCompletionSource, lock — можно.
//
// Подумай, прежде чем писать:
//   • Где опасная гонка между "отменили ожидание" и "отдали элемент ждущему"?
//   • Зачем TaskCreationOptions.RunContinuationsAsynchronously?
//     Что будет, если завершать TaskCompletionSource под lock'ом без него?
//   • Что лучше: два SemaphoreSlim или свои очереди ожидающих (TCS)?
//   • Как не накопить CancellationTokenRegistration (утечка памяти)?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task5_"
// ============================================================================

public sealed class AsyncBoundedQueue<T>
{
    public AsyncBoundedQueue(int capacity)
    {
        throw new NotImplementedException();
    }

    public int Count => throw new NotImplementedException();

    public Task EnqueueAsync(T item, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task<T> DequeueAsync(CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public bool TryEnqueue(T item)
    {
        throw new NotImplementedException();
    }

    public bool TryDequeue(out T item)
    {
        throw new NotImplementedException();
    }

    public void Complete()
    {
        throw new NotImplementedException();
    }
}
