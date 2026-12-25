namespace Tasks.Task145_BookingCalendar.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 145. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Инвариант: брони не пересекаются, значит, упорядочены и по Start, и по End.
// Новая [s, e) может пересечься только с:
//   • предшественником — бронью с наибольшим Start <= s (если её End > s);
//   • преемником — бронью с наименьшим Start >= s (если её Start < e).
// Остальные слева кончаются раньше предшественника, остальные справа
// начинаются позже преемника.
//
// Компаратор сравнивает только Start, поэтому Floor/Ceiling получаются из
// GetViewBetween(границы-«пустышки») и Max/Min представления.
// ============================================================================

public readonly record struct Booking(int Start, int End);

public sealed class BookingCalendar
{
    private sealed class ByStart : IComparer<Booking>
    {
        public int Compare(Booking x, Booking y) => x.Start.CompareTo(y.Start);
    }

    private readonly SortedSet<Booking> _set = new(new ByStart());

    public IReadOnlyList<Booking> Bookings => _set.ToList();

    // Бронь с наибольшим Start <= x.
    private Booking? Floor(int x)
    {
        if (_set.Count == 0 || _set.Min.Start > x)
            return null;
        return _set.GetViewBetween(_set.Min, new Booking(x, x)).Max;
    }

    // Бронь с наименьшим Start >= x.
    private Booking? Ceiling(int x)
    {
        if (_set.Count == 0 || _set.Max.Start < x)
            return null;
        return _set.GetViewBetween(new Booking(x, x), _set.Max).Min;
    }

    public bool TryBook(int start, int end)
    {
        if (start >= end)
            throw new ArgumentException("start должен быть меньше end");

        if (Floor(start) is { } prev && prev.End > start)
            return false;
        if (Ceiling(start) is { } next && next.Start < end)
            return false;

        _set.Add(new Booking(start, end));
        return true;
    }

    public bool Cancel(int start, int end)
    {
        if (Floor(start) is { } b && b.Start == start && b.End == end)
            return _set.Remove(b);
        return false;
    }

    public int NextFree(int from, int duration)
    {
        if (duration <= 0)
            throw new ArgumentOutOfRangeException(nameof(duration));

        var s = from;
        while (true)
        {
            if (Floor(s) is { } prev && prev.End > s)
            {
                s = prev.End;
                continue;
            }

            if (Ceiling(s) is { } next && next.Start < s + duration)
            {
                s = next.End;
                continue;
            }

            return s;
        }
    }
}
