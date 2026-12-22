namespace Tasks.Task24_ParallelSum.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 24. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// sum += x — это чтение, сложение и запись: потоки затирают друг друга.
//
// Interlocked.Add на каждый элемент заставляет все ядра бороться за одну
// кэш-линию. С локальной суммой синхронизация нужна только один раз на поток,
// в localFinally.
//
// Parallel.For — для работы процессора. Для ввода-вывода нужны async и
// Task.WhenAll: там потоки во время ожидания не нужны.
//
// То же короче: items.AsParallel().WithDegreeOfParallelism(n).Sum(selector).
// ============================================================================

public static class ParallelSum
{
    public static long Sum(
        IReadOnlyList<int> items,
        Func<int, long> selector,
        int maxDegree,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(selector);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxDegree, 1);

        var options = new ParallelOptions
        {
            MaxDegreeOfParallelism = maxDegree,
            CancellationToken = cancellationToken,
        };
        long total = 0;

        Parallel.For(
            0, items.Count, options,
            () => 0L,
            (i, _, local) => local + selector(items[i]),
            local => Interlocked.Add(ref total, local));

        return total;
    }
}
