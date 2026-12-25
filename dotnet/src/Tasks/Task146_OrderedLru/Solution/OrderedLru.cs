namespace Tasks.Task146_OrderedLru.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 146. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Порядок в OrderedDictionary = порядок свежести: индекс 0 — самый давний,
// последний индекс — самый свежий. «Обновить» ключ = удалить и добавить в
// конец. Вытеснение = RemoveAt(0).
//
// Цена: Remove и RemoveAt(0) сдвигают элементы, то есть O(n), а не O(1) как у
// классического «словарь + связный список». Для кэша на сотни записей это
// незаметно и код намного короче; для больших кэшей берут Dictionary +
// LinkedList (задача 1b).
// ============================================================================

public sealed class OrderedLru<TKey, TValue> where TKey : notnull
{
    private readonly int _capacity;
    private readonly OrderedDictionary<TKey, TValue> _items = new();

    public OrderedLru(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        _capacity = capacity;
    }

    public int Count => _items.Count;

    public IReadOnlyList<TKey> KeysOldestFirst => _items.Keys.ToList();

    public void Put(TKey key, TValue value)
    {
        _items.Remove(key);
        _items.Add(key, value);
        if (_items.Count > _capacity)
            _items.RemoveAt(0);
    }

    public bool TryGet(TKey key, out TValue value)
    {
        if (!_items.Remove(key, out value!))
            return false;
        _items.Add(key, value);
        return true;
    }

    public bool Peek(TKey key, out TValue value) => _items.TryGetValue(key, out value!);
}
