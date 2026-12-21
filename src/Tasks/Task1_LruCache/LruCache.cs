namespace Tasks.Task1_LruCache;

// ============================================================================
// Задача 1: LRU-кэш
// ============================================================================
//
// Реализуй кэш с ограниченной ёмкостью и вытеснением по LRU
// (Least Recently Used — вытесняется элемент, к которому дольше всего
// не обращались).
//
// Требования:
//   1. Get и Put — за O(1).
//   2. И Get (успешный), и Put считаются "обращением" к ключу.
//   3. Put существующего ключа обновляет значение и делает ключ "свежим".
//   4. При превышении capacity вытесняется самый давно использованный ключ.
//   5. capacity <= 0  ->  ArgumentOutOfRangeException.
//   6. Кэш должен быть потокобезопасным (будет использоваться как singleton
//      в ASP.NET Core сервисе).
//
// Нельзя использовать готовые реализации кэша (MemoryCache и т.п.).
// Стандартные коллекции (Dictionary, LinkedList, ...) — можно.
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task1_"
// ============================================================================

// Структуры данных:
//   _map  : Dictionary<TKey, LinkedListNode<Entry>>  — поиск узла по ключу за O(1).
//   _list : LinkedList<Entry>                        — порядок использования:
//           First = самый старый, Last = самый свежий.
//   Имея ссылку на узел, LinkedList удаляет/вставляет его за O(1).
//   В узле храним и ключ, и значение: при вытеснении берём _list.First
//   и по его Key удаляем запись из словаря.
//
// Синхронизация:
//   Каждая операция (даже TryGet!) меняет ДВЕ структуры согласованно,
//   поэтому нужна атомарность всей операции, а не отдельных коллекций.
//   ConcurrentDictionary тут не помогает: словарь будет консистентен,
//   а список — нет, и между ними возможна рассинхронизация.
//   ReaderWriterLockSlim тоже не даёт выигрыша: "чтение" (TryGet)
//   модифицирует список, т.е. по сути является записью.
//   Поэтому — один простой lock. Критическая секция короткая и без I/O.
//   (При высокой конкуренции: шардирование на N независимых кэшей по хэшу
//   ключа, либо приближённый LRU с буферизацией обращений, как в Caffeine.)
public sealed class LruCache<TKey, TValue> where TKey : notnull
{
    private readonly record struct Entry(TKey Key, TValue Value);

    private readonly int _capacity;
    private readonly Dictionary<TKey, LinkedListNode<Entry>> _map;
    private readonly LinkedList<Entry> _list = new();
    private readonly Lock _sync = new(); // .NET 9+: System.Threading.Lock

    public LruCache(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);

        _capacity = capacity;
        _map = new Dictionary<TKey, LinkedListNode<Entry>>(capacity);
    }

    public int Count
    {
        get
        {
            lock (_sync)
            {
                return _map.Count;
            }
        }
    }

    public bool TryGet(TKey key, out TValue value)
    {
        lock (_sync)
        {
            // Один lookup вместо ContainsKey + индексатор.
            if (!_map.TryGetValue(key, out var node))
            {
                value = default!;
                return false;
            }

            MoveToMostRecent(node);
            value = node.Value.Value;
            return true;
        }
    }

    public void Put(TKey key, TValue value)
    {
        lock (_sync)
        {
            if (_map.TryGetValue(key, out var existing))
            {
                // Обновление: новое значение + ключ становится самым свежим.
                // Ничего не вытесняем — размер не меняется.
                existing.Value = new Entry(key, value);
                MoveToMostRecent(existing);
                return;
            }

            if (_map.Count == _capacity)
            {
                var oldest = _list.First!;
                _list.RemoveFirst();
                _map.Remove(oldest.Value.Key);
            }

            _map[key] = _list.AddLast(new Entry(key, value));
        }
    }

    private void MoveToMostRecent(LinkedListNode<Entry> node)
    {
        if (node == _list.Last)
            return;

        _list.Remove(node); // Remove(node) — O(1), в отличие от Remove(value) — O(n)
        _list.AddLast(node);
    }
}
