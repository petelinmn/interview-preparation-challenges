namespace Tasks.Task58_RunningMedian.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 58. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Две кучи: _low — max-куча меньшей половины, _high — min-куча большей.
// Инвариант: любой элемент _low <= любому элементу _high, а размеры отличаются
// не больше чем на один (в _low может быть на один элемент больше).
//
// Тогда медиана всегда у вершин: при нечётном числе элементов — вершина _low,
// при чётном — среднее вершин обеих куч. Доступ O(1).
//
// Add: кладём число в нужную половину (<= вершины _low — вниз, иначе вверх),
// затем перебрасываем одну вершину, если размеры разошлись. Каждая операция
// O(log n).
//
// PriorityQueue<TElement, TPriority> — min-куча. Для max-кучи передаём
// компаратор, который сравнивает наоборот.
//
// Среднее двух чисел считаем как a + (b - a) / 2: так нет переполнения для
// очень больших значений.
// ============================================================================

public sealed class RunningMedian
{
    private readonly PriorityQueue<double, double> _low = new(Comparer<double>.Create((a, b) => b.CompareTo(a)));
    private readonly PriorityQueue<double, double> _high = new();

    public int Count => _low.Count + _high.Count;

    public double Median
    {
        get
        {
            if (Count == 0) throw new InvalidOperationException("No values.");

            var lower = _low.Peek();
            if (_low.Count > _high.Count) return lower;

            var upper = _high.Peek();
            return lower + (upper - lower) / 2;
        }
    }

    public void Add(double value)
    {
        if (double.IsNaN(value)) throw new ArgumentException("NaN is not allowed.", nameof(value));

        if (_low.Count == 0 || value <= _low.Peek())
            _low.Enqueue(value, value);
        else
            _high.Enqueue(value, value);

        if (_low.Count > _high.Count + 1)
        {
            var moved = _low.Dequeue();
            _high.Enqueue(moved, moved);
        }
        else if (_high.Count > _low.Count)
        {
            var moved = _high.Dequeue();
            _low.Enqueue(moved, moved);
        }
    }
}
