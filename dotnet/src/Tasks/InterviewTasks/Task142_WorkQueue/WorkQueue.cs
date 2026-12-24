namespace Tasks.InterviewTasks.Task142_WorkQueue;

// ============================================================================
// Задача 142: очередь фоновой обработки на Channel
// ============================================================================
//
// Контекст. HTTP-запросы кладут работу в очередь, а фоновые обработчики
// разбирают её. Очередь ограничена: если обработчики не успевают,
// отправитель должен ждать, а не копить память.
//
// Требования:
//   1. Конструктор: workerCount обработчиков (задач) читают одну общую
//      очередь емкостью capacity. handler(item, ct) вызывается для каждого
//      элемента ровно один раз. workerCount < 1 или capacity < 1 ->
//      ArgumentOutOfRangeException.
//   2. EnqueueAsync(item, ct) кладёт элемент. Если очередь заполнена,
//      ждёт места (backpressure). Отмена ожидания -> OperationCanceledException,
//      элемент не попадает в очередь.
//   3. Одновременно выполняется не больше workerCount обработчиков.
//   4. Исключение из handler не убивает обработчика: он берёт следующий
//      элемент. Failed растёт на 1, вызывается onError(item, exception),
//      если он задан. Исключение из самого onError игнорируется.
//      Processed — число успешно обработанных элементов.
//   5. CompleteAsync() — штатная остановка: новые элементы больше не
//      принимаются (EnqueueAsync бросает InvalidOperationException),
//      а все уже принятые элементы обрабатываются до конца. Возвращается,
//      когда очередь пуста и все обработчики закончили. Повторный вызов
//      безопасен.
//   6. DisposeAsync() — быстрая остановка: токен, переданный в handler,
//      отменяется, необработанные элементы не обрабатываются, возвращается
//      после завершения обработчиков. После него EnqueueAsync бросает
//      InvalidOperationException. Повторный вызов безопасен.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Что делать с необработанными при
//      остановке — потерять или сохранить? Нужны ли повторы? Порядок?)
//   • Чем bounded-очередь лучше unbounded? Что значит FullMode.Wait?
//   • Чем штатная остановка отличается от быстрой? Когда нужна каждая?
//   • Что будет, если handler бросает исключение и обработчик не защищён?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task142_"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Channel.CreateBounded<T>(new BoundedChannelOptions(capacity)).
//   2. Каждый обработчик: await foreach (var x in reader.ReadAllAsync(token)).
//   3. Complete() у writer'а заканчивает ReadAllAsync после опустошения.
//   4. Для быстрой остановки нужен свой CancellationTokenSource.
// ============================================================================

public sealed class WorkQueue<T> : IAsyncDisposable
{
    public WorkQueue(
        int workerCount,
        int capacity,
        Func<T, CancellationToken, Task> handler,
        Action<T, Exception>? onError = null)
    {
        throw new NotImplementedException();
    }

    public int Processed => throw new NotImplementedException();

    public int Failed => throw new NotImplementedException();

    public ValueTask EnqueueAsync(T item, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    public Task CompleteAsync()
    {
        throw new NotImplementedException();
    }

    public ValueTask DisposeAsync()
    {
        throw new NotImplementedException();
    }
}
