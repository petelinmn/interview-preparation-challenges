namespace Tasks.Task148_WindowRange.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 148. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Окно по порядку — Queue<(значение, номер)>. Для Min/Max — SortedSet
// тех же пар: уникальный номер делает ключи различными, поэтому дубликаты
// значений не теряются. SortedSet.Min и Max идут по крайним веткам дерева,
// O(log n); RemoveOldest удаляет ту же пару из множества, O(log n).
// ============================================================================

public sealed class WindowRange
{
    private readonly Queue<(int Value, long Id)> _queue = new();
    private readonly SortedSet<(int Value, long Id)> _sorted = new();
    private long _nextId;

    public int Count => _queue.Count;

    public int Min => _sorted.Count > 0 ? _sorted.Min.Value : throw new InvalidOperationException("Окно пусто");

    public int Max => _sorted.Count > 0 ? _sorted.Max.Value : throw new InvalidOperationException("Окно пусто");

    public void Add(int value)
    {
        var item = (value, _nextId++);
        _queue.Enqueue(item);
        _sorted.Add(item);
    }

    public int RemoveOldest()
    {
        if (_queue.Count == 0)
            throw new InvalidOperationException("Окно пусто");
        var item = _queue.Dequeue();
        _sorted.Remove(item);
        return item.Value;
    }
}
