namespace Tasks.Task144_RateTable.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 144. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// SortedList<K,V> хранит ключи и значения в двух отсортированных массивах,
// а свойство Keys отдаёт IList<K> с доступом по индексу за O(1). Это позволяет
// написать бинарный поиск «последний ключ <= x» самому: готового Floor в
// BCL нет (в SortedSet есть GetViewBetween, но не для SortedList).
//
// ProgressiveTax: идём по ступеням слева направо; ступень i покрывает
// [From_i, From_{i+1}), у последней верхней границы нет.
// ============================================================================

public sealed class RateTable
{
    private readonly SortedList<decimal, decimal> _steps = new();

    public RateTable(IEnumerable<(decimal From, decimal Rate)> steps)
    {
        ArgumentNullException.ThrowIfNull(steps);
        foreach (var (from, rate) in steps)
        {
            if (rate is < 0m or > 1m)
                throw new ArgumentOutOfRangeException(nameof(steps), "Ставка должна быть в [0, 1]");
            if (!_steps.TryAdd(from, rate))
                throw new ArgumentException($"Ступень {from} повторяется", nameof(steps));
        }

        if (_steps.Count == 0)
            throw new ArgumentException("Нужна хотя бы одна ступень", nameof(steps));
    }

    // Индекс последнего ключа <= amount или -1.
    private int FloorIndex(decimal amount)
    {
        var keys = _steps.Keys;
        int lo = 0, hi = keys.Count - 1, found = -1;
        while (lo <= hi)
        {
            var mid = lo + (hi - lo) / 2;
            if (keys[mid] <= amount)
            {
                found = mid;
                lo = mid + 1;
            }
            else
            {
                hi = mid - 1;
            }
        }

        return found;
    }

    public decimal RateFor(decimal amount)
    {
        var i = FloorIndex(amount);
        if (i < 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Сумма меньше первой ступени");
        return _steps.Values[i];
    }

    public decimal ProgressiveTax(decimal amount)
    {
        var last = FloorIndex(amount);
        if (last < 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Сумма меньше первой ступени");

        decimal tax = 0;
        for (var i = 0; i <= last; i++)
        {
            var upper = i == last ? amount : _steps.Keys[i + 1];
            tax += (upper - _steps.Keys[i]) * _steps.Values[i];
        }

        return tax;
    }
}
