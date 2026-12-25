namespace Tasks.Task147_Neighbors.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 147. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Floor(x)   = Max представления [Min, x]; Ceiling(x) = Min представления [x, Max].
// Перед созданием представления проверяем, что оно не пустое по границам
// (иначе GetViewBetween бросит ArgumentException при lo > hi).
//
// Lower/Higher: Floor/Ceiling включают x, а нужны строгие неравенства. Берём
// то же представление и идём по нему с нужного края до первого элемента,
// не равного x: это не более двух шагов. Писать x - 1 / x + 1 нельзя:
// они переполняются на int.MinValue / int.MaxValue.
//
// Nearest: сравниваем Floor и Ceiling, при равных расстояниях выбираем меньший.
// Расстояния считаем в long, чтобы не переполниться.
//
// Сложность каждого запроса — O(log n) (View.Max/Min идут по дереву).
// CountInRange через view.Count — O(k) на размер представления: для
// настоящего O(log n) нужен order-statistic tree, которого в BCL нет.
// ============================================================================

public sealed class OrderedPoints
{
    private readonly SortedSet<int> _set = new();

    public bool Add(int x) => _set.Add(x);

    public int? Floor(int x)
    {
        if (_set.Count == 0 || _set.Min > x)
            return null;
        return _set.GetViewBetween(_set.Min, x).Max;
    }

    public int? Ceiling(int x)
    {
        if (_set.Count == 0 || _set.Max < x)
            return null;
        return _set.GetViewBetween(x, _set.Max).Min;
    }

    public int? Lower(int x)
    {
        if (_set.Count == 0 || _set.Min >= x)
            return null;
        foreach (var v in _set.GetViewBetween(_set.Min, x).Reverse())
            if (v < x)
                return v;
        return null;
    }

    public int? Higher(int x)
    {
        if (_set.Count == 0 || _set.Max <= x)
            return null;
        foreach (var v in _set.GetViewBetween(x, _set.Max))
            if (v > x)
                return v;
        return null;
    }

    public int? Nearest(int x)
    {
        var f = Floor(x);
        var c = Ceiling(x);
        if (f is null)
            return c;
        if (c is null)
            return f;
        return (long)x - f.Value <= (long)c.Value - x ? f : c;
    }

    public int CountInRange(int lo, int hi)
    {
        if (lo > hi || _set.Count == 0 || _set.Max < lo || _set.Min > hi)
            return 0;
        return _set.GetViewBetween(lo, hi).Count;
    }
}
