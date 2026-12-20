namespace Tasks.Task24_ParallelSum;

// ============================================================================
// Задача 24: параллельная сумма
// ============================================================================
//
// Контекст. Для каждого элемента нужно посчитать что-то тяжёлое для
// процессора и сложить результаты. Ядер несколько — используем их.
//
// Требования:
//   1. Sum возвращает сумму selector(item) по всем элементам (0 для пустого
//      списка).
//   2. selector вызывается ровно один раз на элемент, одновременно — не более
//      чем в maxDegree потоков. При maxDegree > 1 вызовы идут параллельно.
//   3. Ошибки selector летят наружу в AggregateException.
//   4. Отмена cancellationToken -> OperationCanceledException.
//   5. items / selector == null -> ArgumentNullException;
//      maxDegree < 1 -> ArgumentOutOfRangeException.
//
// Подумай, прежде чем писать:
//   • Почему "sum += selector(item)" внутри Parallel.For даёт неверный ответ?
//   • Почему Interlocked.Add на каждый элемент — правильно, но медленно?
//   • Parallel.For или Task.WhenAll: что для вычислений, а что для ввода-вывода?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task24"
//
// Подсказки, если застрянешь (читай по одной):
//   1. У Parallel.For есть перегрузка с локальным состоянием потока:
//      localInit, body, localFinally.
//   2. maxDegree и токен задаются через ParallelOptions.
// ============================================================================

public static class ParallelSum
{
    public static long Sum(
        IReadOnlyList<int> items,
        Func<int, long> selector,
        int maxDegree,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
