namespace Tasks.Task8_IntervalSet.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 8. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Структура: SortedList<int, int> (start -> end). Инвариант: интервалы
// не пересекаются и не соприкасаются, отсортированы по start. Тогда они
// отсортированы и по end — значит, бинарный поиск работает и по Values.
//
// Почему SortedList: у него индексируемые Keys/Values, поэтому бинарный
// поиск "первый интервал с end >= x" пишется в 10 строк. У SortedDictionary
// и SortedSet индексов нет (у SortedSet есть GetViewBetween, но код сложнее).
//
// Сложность (n — число интервалов, k — сколько интервалов задела операция):
//   Contains   — O(log n);
//   Add/Remove — O(log n + k) на поиск и слияние, но вставка/удаление
//                в SortedList сдвигает массив: O(n) в худшем случае.
//   Для десятков тысяч интервалов это незаметно (memmove очень быстрый).
//   Если нужна гарантия O(log n) — сбалансированное дерево (SortedSet
//   с компаратором по Start, или своё interval tree).
//
// Типичные ошибки, которые ловят тесты:
//   • касание не сливается: [1,3) + [3,5) должно дать [1,5);
//   • Add поглощает несколько интервалов сразу, а не только соседа;
//   • Remove "в дырку" или "по касанию" ничего не должен менять;
//   • Remove внутри интервала должен оставить два хвоста;
//   • TotalLength в int переполняется: [int.MinValue, int.MaxValue).
// ============================================================================

public readonly record struct Interval(int Start, int End)
{
    public int Length => End - Start;

    public override string ToString() => $"[{Start}, {End})";
}

public sealed class IntervalSet
{
    private readonly SortedList<int, int> _intervals = new(); // start -> end

    public long TotalLength { get; private set; }

    public void Add(int start, int end)
    {
        Validate(start, end);
        if (start == end)
            return;

        // Первый интервал, который может слиться с новым: его end >= start
        // (именно >=, чтобы [1,3) слился с [3,5) — касание).
        var i = FirstWithEndAtLeast(start);

        // Сливаем всё, что начинается не позже end (снова <=, ради касания справа)
        while (i < _intervals.Count && _intervals.Keys[i] <= end)
        {
            var s = _intervals.Keys[i];
            var e = _intervals.Values[i];
            start = Math.Min(start, s);
            end = Math.Max(end, e);
            TotalLength -= (long)e - s;
            _intervals.RemoveAt(i); // следующий интервал сдвинулся на место i
        }

        _intervals.Add(start, end);
        TotalLength += (long)end - start;
    }

    public void Remove(int start, int end)
    {
        Validate(start, end);
        if (start == end)
            return;

        // Первый интервал, который реально пересекается: end > start (строго —
        // интервал, который заканчивается ровно в start, не задет).
        var i = FirstWithEndAtLeast(start + 1L);

        // Хвосты складываем отдельно: вставлять в SortedList посреди цикла нельзя
        Interval? left = null, right = null;

        while (i < _intervals.Count && _intervals.Keys[i] < end)
        {
            var s = _intervals.Keys[i];
            var e = _intervals.Values[i];
            TotalLength -= (long)e - s;
            _intervals.RemoveAt(i);

            if (s < start) left = new Interval(s, start);  // такой может быть только первый
            if (e > end) right = new Interval(end, e);     // и только последний
        }

        foreach (var piece in new[] { left, right })
        {
            if (piece is { } p)
            {
                _intervals.Add(p.Start, p.End);
                TotalLength += p.Length;
            }
        }
    }

    public bool Contains(int point)
    {
        // Единственный кандидат — первый интервал с end > point
        var i = FirstWithEndAtLeast(point + 1L);
        return i < _intervals.Count && _intervals.Keys[i] <= point;
    }

    public IReadOnlyList<Interval> GetIntervals()
    {
        var result = new List<Interval>(_intervals.Count);
        for (var i = 0; i < _intervals.Count; i++)
            result.Add(new Interval(_intervals.Keys[i], _intervals.Values[i]));
        return result;
    }

    // ---------------------------------------------------------------- внутреннее

    // Бинарный поиск: индекс первого интервала с End >= value (Count, если такого нет).
    // value — long, чтобы point + 1 не переполнился при point == int.MaxValue.
    private int FirstWithEndAtLeast(long value)
    {
        var ends = _intervals.Values;
        int lo = 0, hi = ends.Count;
        while (lo < hi)
        {
            var mid = lo + (hi - lo) / 2;
            if (ends[mid] >= value)
                hi = mid;
            else
                lo = mid + 1;
        }
        return lo;
    }

    private static void Validate(int start, int end)
    {
        if (start > end)
            throw new ArgumentException($"start ({start}) must not be greater than end ({end}).");
    }
}
