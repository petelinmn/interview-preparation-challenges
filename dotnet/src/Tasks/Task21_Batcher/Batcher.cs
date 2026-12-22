namespace Tasks.Task21_Batcher;

// ============================================================================
// Задача 21: объединение запросов в пачки (batching)
// ============================================================================
//
// Контекст. Писать в базу по одной записи дорого. Копим записи и пишем пачкой:
// когда набралось maxSize штук или прошло maxDelay.
//
// Требования:
//   1. Пачка уходит в handler, как только в ней maxSize элементов, или через
//      maxDelay после ПЕРВОГО её элемента — что наступит раньше.
//   2. Задача AddAsync завершается, когда handler обработал пачку с этим
//      элементом. Ошибку handler получают все элементы пачки.
//   3. Каждый элемент попадает ровно в одну пачку, порядок внутри пачки —
//      порядок добавления. В пачке не больше maxSize, пустых пачек нет.
//   4. Пока обрабатывается одна пачка, копится следующая; пачки могут
//      обрабатываться параллельно.
//   5. Ошибка одной пачки не ломает следующие.
//   6. Потокобезопасность; handler вызывается вне lock.
//   7. maxSize < 1 или maxDelay <= 0 -> ArgumentOutOfRangeException;
//      handler == null -> ArgumentNullException.
//
// Пауза делается через delayAsync, если он передан, иначе через Task.Delay.
//
// Подумай, прежде чем писать:
//   • Как вернуть вызывающему задачу, которую завершит кто-то другой?
//   • Что если таймер сработал одновременно с заполнением пачки?
//   • Зачем TaskCreationOptions.RunContinuationsAsynchronously?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task21"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Пачка — это объект: список, TaskCompletionSource и отмена таймера.
//   2. Отправляет пачку тот, кто под lock убрал её из поля "текущая".
// ============================================================================

public sealed class Batcher<T>
{
    public Batcher(
        int maxSize,
        TimeSpan maxDelay,
        Func<IReadOnlyList<T>, Task> handler,
        Func<TimeSpan, CancellationToken, Task>? delayAsync = null)
    {
        throw new NotImplementedException();
    }

    public Task AddAsync(T item)
    {
        throw new NotImplementedException();
    }
}
