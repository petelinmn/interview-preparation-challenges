using System.Collections.Concurrent;

namespace Tasks.Task78_ParallelForEach.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 78. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Parallel.ForEachAsync (.NET 6+) принимает асинхронное тело, ограничивает
// параллелизм через ParallelOptions.MaxDegreeOfParallelism и передаёт в тело
// токен, который отменяется при ошибке соседа или отмене снаружи. Старый
// Parallel.ForEach с `async` лямбдой — ловушка: лямбда превращается в
// async void, цикл «заканчивается» мгновенно, исключения теряются.
//
// По умолчанию MaxDegreeOfParallelism = число ядер, что для ввода-вывода
// (сеть, диск) часто слишком мало или много: задавайте явно.
//
// Результаты складываем в ConcurrentDictionary: обычный Dictionary при
// параллельной записи портится (теряются записи, возможны зацикливания
// внутренних структур).
//
// PLINQ: AsParallel() делит работу между ядрами, но порядок результатов
// не гарантирован. AsOrdered() восстанавливает порядок ценой буферизации.
// Если порядок не важен, AsOrdered не нужен: быстрее. PLINQ выигрывает на
// тяжёлых по CPU операциях над большим числом элементов. На коротких
// операциях накладные расходы на разбиение и слияние сильнее выигрыша.
//
// CountPrimes: AsParallel().Count(predicate). Побочных эффектов нет, делегат
// чистый — идеальный случай для PLINQ. Проверка простоты — деление до sqrt(n).
// ============================================================================

public static class ParallelLoops
{
    public static async Task<IReadOnlyDictionary<int, string>> FetchAllAsync(
        IEnumerable<int> ids,
        Func<int, CancellationToken, ValueTask<string>> fetch,
        int maxDegree,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);
        ArgumentNullException.ThrowIfNull(fetch);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxDegree);

        var results = new ConcurrentDictionary<int, string>();
        var options = new ParallelOptions
        {
            MaxDegreeOfParallelism = maxDegree,
            CancellationToken = cancellationToken,
        };

        await Parallel.ForEachAsync(ids, options, async (id, ct) =>
        {
            results[id] = await fetch(id, ct).ConfigureAwait(false);
        }).ConfigureAwait(false);

        return results;
    }

    public static int[] SquaresInOrder(IReadOnlyList<int> numbers)
    {
        ArgumentNullException.ThrowIfNull(numbers);

        return numbers.AsParallel().AsOrdered().Select(n => n * n).ToArray();
    }

    public static int CountPrimes(int from, int toExclusive)
    {
        if (toExclusive <= from) return 0;

        return ParallelEnumerable.Range(from, toExclusive - from).Count(IsPrime);
    }

    private static bool IsPrime(int n)
    {
        if (n < 2) return false;
        if (n % 2 == 0) return n == 2;

        for (var d = 3; (long)d * d <= n; d += 2)
            if (n % d == 0) return false;

        return true;
    }
}
