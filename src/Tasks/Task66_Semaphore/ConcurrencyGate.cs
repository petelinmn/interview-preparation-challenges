namespace Tasks.Task66_Semaphore;

// ============================================================================
// Задача 66: Ограничитель параллелизма на SemaphoreSlim
// ============================================================================
//
// Ознакомительная задача: SemaphoreSlim как «счётчик свободных мест»,
// асинхронное ожидание WaitAsync, освобождение в finally.
//
// Требования:
//   1. new ConcurrencyGate(max): max <= 0 -> ArgumentOutOfRangeException.
//   2. RunAsync(work, ct) выполняет work, но одновременно работают не более
//      max операций. Остальные ждут АСИНХРОННО (без блокировки потоков).
//   3. Результат work возвращается как есть; исключение work пролетает наружу.
//   4. Место освобождается всегда: и после успеха, и после исключения.
//   5. Если токен отменён, пока операция ждёт своей очереди, RunAsync бросает
//      OperationCanceledException, work не запускается, а лишнего «места» не
//      появляется (счётчик не должен стать больше max).
//   6. Running — сколько операций выполняется прямо сейчас (ожидающие
//      в очереди не считаются).
//
// Подумай, прежде чем писать:
//   • Чем WaitAsync отличается от Wait и почему в async-коде нужен именно он?
//   • Где вызывать Release: в finally? А если WaitAsync сам бросил исключение?
//   • Что случится, если вызвать Release без успешного Wait?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task66_"
// ============================================================================

public sealed class ConcurrencyGate
{
    public ConcurrencyGate(int maxConcurrency) => throw new NotImplementedException();

    public int Running => throw new NotImplementedException();

    public Task<T> RunAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();
}
