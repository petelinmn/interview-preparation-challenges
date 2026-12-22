namespace Tasks.Task78_ParallelForEach;

// ============================================================================
// Задача 78: Parallel.ForEachAsync и PLINQ
// ============================================================================
//
// Ознакомительная задача: готовые средства параллелизма вместо ручных
// потоков.
//
// 1. ParallelLoops.FetchAllAsync(ids, fetch, maxDegree, ct)
//    Для каждого id вызывает fetch(id, ct) и возвращает словарь
//    {id -> результат}. Одновременно выполняется не более maxDegree вызовов.
//    Если fetch упал, остальные вызовы отменяются (токен, переданный
//    в fetch, отменяется), а исключение пробрасывается наружу.
//    Отмена внешнего ct -> OperationCanceledException.
//    maxDegree <= 0 -> ArgumentOutOfRangeException.
//
// 2. ParallelLoops.SquaresInOrder(numbers)
//    Возвращает квадраты чисел В ТОМ ЖЕ ПОРЯДКЕ, но вычисляет их параллельно
//    (PLINQ). Подсказка: у PLINQ по умолчанию порядок НЕ сохраняется.
//
// 3. ParallelLoops.CountPrimes(from, toExclusive)
//    Количество простых чисел в диапазоне [from, toExclusive), параллельно.
//    Простое число — натуральное > 1 без делителей кроме 1 и себя.
//
// Подумай, прежде чем писать:
//   • Чем Parallel.ForEachAsync отличается от Parallel.ForEach + async-лямбда?
//   • Какую роль играет MaxDegreeOfParallelism и каков он по умолчанию?
//   • Почему нельзя писать в обычный Dictionary из параллельных потоков?
//   • Когда PLINQ даёт выигрыш, а когда только добавляет накладные расходы?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task78_"
// ============================================================================

public static class ParallelLoops
{
    public static Task<IReadOnlyDictionary<int, string>> FetchAllAsync(
        IEnumerable<int> ids,
        Func<int, CancellationToken, ValueTask<string>> fetch,
        int maxDegree,
        CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public static int[] SquaresInOrder(IReadOnlyList<int> numbers) => throw new NotImplementedException();

    public static int CountPrimes(int from, int toExclusive) => throw new NotImplementedException();
}
