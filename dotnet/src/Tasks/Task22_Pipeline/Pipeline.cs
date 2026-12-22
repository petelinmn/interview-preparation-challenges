namespace Tasks.Task22_Pipeline;

// ============================================================================
// Задача 22: конвейер producer -> workers -> consumer на Channel<T>
// ============================================================================
//
// Контекст. Нужно прочитать большой список, обработать элементы параллельно
// (скачать, посчитать) и по одному записать результаты. Всё в память не лезет.
//
// Требования:
//   1. source обрабатывают workers параллельных обработчиков (transform).
//   2. consume вызывается строго по одному (никогда не параллельно), для
//      каждого результата. Порядок результатов не важен.
//   3. Backpressure: если consume тормозит, source не вычитывается вперёд
//      больше чем на 2 * capacity + workers + 2 элементов.
//   4. Первая ошибка (из source, transform или consume) останавливает всех и
//      летит наружу с исходным типом.
//   5. Отмена cancellationToken -> OperationCanceledException.
//   6. Метод завершается, только когда все стадии остановились.
//   7. null-аргументы -> ArgumentNullException; workers < 1 или capacity < 1
//      -> ArgumentOutOfRangeException.
//
// Подумай, прежде чем писать:
//   • Чем CreateBounded отличается от CreateUnbounded?
//   • Кто и когда должен вызвать Writer.Complete() у каждого канала?
//   • Что произойдёт с producer, если все workers упали, а канал полон?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task22"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Два ограниченных канала: вход и выход.
//   2. Общий связанный CancellationTokenSource: любая упавшая стадия
//      отменяет его.
// ============================================================================

public static class Pipeline
{
    public static Task RunAsync<TIn, TOut>(
        IEnumerable<TIn> source,
        Func<TIn, CancellationToken, Task<TOut>> transform,
        Func<TOut, CancellationToken, Task> consume,
        int workers,
        int capacity,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
