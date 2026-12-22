namespace Tasks.Task1b_SimpleLru;

// ============================================================================
// Задача 1b: LRU-кэш (однопоточный)
// ============================================================================
//
// Реализуй кэш с ограниченной ёмкостью и вытеснением по LRU
// (Least Recently Used — вытесняется элемент, к которому дольше всего
// не обращались).
//
// Требования:
//   1. TryGet и Put — за O(1).
//   2. И успешный TryGet, и Put считаются "обращением" к ключу.
//      Неуспешный TryGet (промах) порядок НЕ меняет.
//   3. Put существующего ключа обновляет значение и делает ключ "свежим".
//      Размер при этом не меняется, ничего не вытесняется.
//   4. При превышении capacity вытесняется самый давно использованный ключ.
//   5. capacity <= 0  ->  ArgumentOutOfRangeException.
//   6. Значение может быть null (если TValue — ссылочный тип).
//
// Потокобезопасность НЕ нужна.
// Нельзя использовать готовые реализации кэша (MemoryCache и т.п.).
// Стандартные коллекции (Dictionary, LinkedList, ...) — можно.
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task1b"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Dictionary даёт поиск за O(1), но не помнит порядок.
//   2. Порядок можно держать в двусвязном списке: First — старый, Last — свежий.
//   3. LinkedList.Remove(value) — O(n), а LinkedList.Remove(node) — O(1).
//      Значит, словарь должен отдавать... что?
//   4. При вытеснении ты берёшь First. Как понять, какой ключ удалить из словаря?
// ============================================================================

public sealed class SimpleLruCache<TKey, TValue> where TKey : notnull
{
    record CacheItem(TKey key, TValue value);

    int _capacity;
    LinkedList<CacheItem> _list;
    Dictionary<TKey, LinkedListNode<CacheItem>> _dict;
    private readonly Lock _lock = new();
    public SimpleLruCache(int capacity)
    {
        if (capacity <= 0) throw new ArgumentOutOfRangeException();

        _capacity = capacity;
        _list = new LinkedList<CacheItem>();
        _dict = new Dictionary<TKey, LinkedListNode<CacheItem>>();
    }

    public int Count {
        get
        {
            lock (_lock)
            {
                return _list.Count;
            }
        }
    }

    public bool TryGet(TKey key, out TValue value)
    {
        lock (_lock)
        {
            if (!_dict.TryGetValue(key, out var node))
            {
                value = default!;
                return false;
            }

            value = node.Value.value;

            RefreshNode(node);

        }

        return true;
    }

    public void Put(TKey key, TValue value)
    {
        lock (_lock)
        {
            if (_dict.TryGetValue(key, out var current))
            {
                current.Value = new CacheItem(key, value);

                RefreshNode(current);

                return;
            }

            var newNode = _list.AddLast(new CacheItem(key, value));
            _dict.Add(key, newNode);

            if (_list.Count > _capacity)
            {
                _ = _dict.Remove(key: _list.First.Value.key);
                _list.RemoveFirst();
            }
        }
    }

    private void RefreshNode(LinkedListNode<CacheItem> node)
    {
        _list.Remove(node);
        _list.AddLast(node);
    }
}
