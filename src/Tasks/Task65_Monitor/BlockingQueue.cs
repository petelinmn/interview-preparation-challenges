namespace Tasks.Task65_Monitor;

// ============================================================================
// Задача 65: Блокирующая очередь на Monitor
// ============================================================================
//
// Ознакомительная задача на примитивы синхронизации: lock, Monitor.Wait и
// Monitor.Pulse. Готовый BlockingCollection<T> использовать нельзя.
//
// Требования:
//   1. new BlockingQueue<T>(capacity): capacity <= 0 -> ArgumentOutOfRangeException.
//   2. Put(item) кладёт элемент; если очередь полна, поток БЛОКИРУЕТСЯ,
//      пока не освободится место.
//   3. Take() достаёт самый старый элемент (FIFO); если очередь пуста,
//      поток блокируется, пока элемент не появится.
//   4. TryTake(timeout, out item) — как Take, но ждёт не дольше timeout.
//      По истечении времени возвращает false (item = default).
//   5. Count — текущее число элементов.
//   6. Безопасно при любом числе производителей и потребителей.
//
// Подумай, прежде чем писать:
//   • Почему ожидание нужно делать в цикле while, а не в if?
//   • Чем Monitor.Wait отличается от Thread.Sleep внутри lock?
//   • Pulse или PulseAll? Что будет, если ждут и производители, и потребители?
//   • Как не ждать дольше timeout, если поток просыпается «зря»?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task65_"
// ============================================================================

public sealed class BlockingQueue<T>
{
    public BlockingQueue(int capacity) => throw new NotImplementedException();

    public int Count => throw new NotImplementedException();

    public void Put(T item) => throw new NotImplementedException();

    public T Take() => throw new NotImplementedException();

    public bool TryTake(TimeSpan timeout, out T? item) => throw new NotImplementedException();
}
