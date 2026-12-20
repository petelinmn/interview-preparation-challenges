namespace Tasks.Task25_MaxTracker.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 25. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Гонка: максимум 10, потоки несут 100 и 50. Оба видят 10, первым пишет 100,
// вторым — 50. Максимум потерян.
//
// CompareExchange(ref x, new, expected) пишет new, только если x всё ещё равен
// expected, и ВСЕГДА возвращает то, что лежало до вызова. Если это не
// expected, кто-то нас опередил: сравниваем уже с новым значением.
//
// Цикл конечен: при каждой неудаче максимум только растёт.
// ============================================================================

public sealed class MaxTracker
{
    private long _max = long.MinValue;

    public long Max => Interlocked.Read(ref _max);

    public bool Report(long value)
    {
        var current = Interlocked.Read(ref _max);
        while (value > current)
        {
            var previous = Interlocked.CompareExchange(ref _max, value, current);
            if (previous == current) return true;
            current = previous;
        }

        return false;
    }
}
