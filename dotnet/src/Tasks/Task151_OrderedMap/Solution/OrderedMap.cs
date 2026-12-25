namespace Tasks.Task151_OrderedMap.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 151. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// OrderedDictionary<K,V>: индексатор по ключу для существующего ключа меняет
// значение на месте (позиция сохраняется), для нового — добавляет в конец.
// Позиции доступны через IndexOf / GetAt / SetAt / Insert / RemoveAt.
//
// Rename: нужно удалить запись и вставить новую НА ТУ ЖЕ позицию:
// index = IndexOf(old); RemoveAt(index); Insert(index, new, value).
// MoveToFront: RemoveAt(index); Insert(0, ...). Все эти операции O(n)
// из-за сдвига, что для конфигураций нормально.
// ============================================================================

public sealed class OrderedMap
{
    private readonly OrderedDictionary<string, string> _items = new(StringComparer.Ordinal);

    public IReadOnlyList<string> Keys => _items.Keys.ToList();

    public void Set(string key, string value) => _items[key] = value;

    public string Get(string key) =>
        _items.TryGetValue(key, out var value) ? value : throw new KeyNotFoundException(key);

    private int Require(string key)
    {
        var index = _items.IndexOf(key);
        return index >= 0 ? index : throw new KeyNotFoundException(key);
    }

    public void MoveToFront(string key)
    {
        var index = Require(key);
        var entry = _items.GetAt(index);
        _items.RemoveAt(index);
        _items.Insert(0, entry.Key, entry.Value);
    }

    public void InsertAfter(string after, string key, string value)
    {
        var index = Require(after);
        if (_items.ContainsKey(key))
            throw new ArgumentException($"Ключ {key} уже есть", nameof(key));
        _items.Insert(index + 1, key, value);
    }

    public void Rename(string oldKey, string newKey)
    {
        var index = Require(oldKey);
        if (oldKey == newKey)
            return;
        if (_items.ContainsKey(newKey))
            throw new ArgumentException($"Ключ {newKey} уже есть", nameof(newKey));

        var value = _items.GetAt(index).Value;
        _items.RemoveAt(index);
        _items.Insert(index, newKey, value);
    }

    public bool Remove(string key) => _items.Remove(key);
}
