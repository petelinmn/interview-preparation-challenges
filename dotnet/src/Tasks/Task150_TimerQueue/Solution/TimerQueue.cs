namespace Tasks.Task150_TimerQueue.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 150. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// SortedSet<(at, seq, id)>: порядок «время, затем очерёдность»; seq растёт
// при каждой постановке, поэтому ключи уникальны и порядок среди равных
// времён — порядок постановки. Dictionary<id, ключ> нужен, чтобы по id найти
// ключ и удалить его из множества за O(log n).
//
// PopDue: пока Min.at <= now — берём Min, удаляем из множества и словаря.
// ============================================================================

public sealed class TimerQueue
{
    private readonly SortedSet<(long At, long Seq, string Id)> _queue = new();
    private readonly Dictionary<string, (long At, long Seq, string Id)> _byId = new(StringComparer.Ordinal);
    private long _seq;

    public int Count => _byId.Count;

    public long? NextAt => _queue.Count > 0 ? _queue.Min.At : null;

    public void Schedule(string id, long at)
    {
        if (string.IsNullOrEmpty(id))
            throw new ArgumentException("id обязателен", nameof(id));

        if (_byId.TryGetValue(id, out var old))
            _queue.Remove(old);

        var key = (at, _seq++, id);
        _queue.Add(key);
        _byId[id] = key;
    }

    public bool Cancel(string id)
    {
        if (id is null || !_byId.Remove(id, out var key))
            return false;
        _queue.Remove(key);
        return true;
    }

    public IReadOnlyList<string> PopDue(long now)
    {
        var due = new List<string>();
        while (_queue.Count > 0 && _queue.Min.At <= now)
        {
            var key = _queue.Min;
            _queue.Remove(key);
            _byId.Remove(key.Id);
            due.Add(key.Id);
        }

        return due;
    }
}
