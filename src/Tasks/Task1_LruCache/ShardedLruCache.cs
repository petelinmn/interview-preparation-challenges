namespace Tasks.Task1_LruCache;

// ============================================================================
// Вариант 2: шардированный LRU-кэш
// ============================================================================
//
// Проблема LruCache: один lock на весь кэш. Под высокой конкуренцией
// (singleton в ASP.NET Core, десятки потоков) все обращения сериализуются
// на одном мониторе — lock contention становится узким местом.
//
// Идея: разбить кэш на N независимых шардов (каждый — обычный LruCache
// со своим lock'ом). Ключ всегда попадает в один и тот же шард по хэшу.
// Потоки, работающие с разными шардами, не мешают друг другу —
// конкуренция за lock падает примерно в N раз.
//
// Компромисс (важно проговорить на собеседовании!):
//   • LRU становится ПРИБЛИЖЁННЫМ: вытесняется самый старый элемент
//     внутри шарда, а не во всём кэше. Если ключи распределены
//     неравномерно, "горячий" шард может вытеснять свежие элементы,
//     пока в соседнем лежат давно не используемые.
//   • Ёмкость делится между шардами: capacity = 100, shards = 8
//     → шарды по 12–13 элементов.
//   • Count — сумма по шардам без общего lock'а, то есть не атомарный
//     снимок, а приблизительное значение при параллельной записи.
//     Но оно никогда не превышает capacity: каждый шард ограничен сам.
//
// При shardCount = 1 поведение в точности совпадает с LruCache.
// ============================================================================
public sealed class ShardedLruCache<TKey, TValue> where TKey : notnull
{
    private readonly LruCache<TKey, TValue>[] _shards;
    private readonly IEqualityComparer<TKey> _comparer = EqualityComparer<TKey>.Default;

    public ShardedLruCache(int capacity, int? shardCount = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);

        // По умолчанию — по числу ядер: больше шардов, чем потоков,
        // которые реально выполняются параллельно, обычно не нужно.
        // Но шардов не может быть больше capacity (иначе пустые шарды ёмкостью 0).
        var shards = shardCount ?? Math.Min(Environment.ProcessorCount, capacity);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(shards, nameof(shardCount));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(shards, capacity, nameof(shardCount));

        _shards = new LruCache<TKey, TValue>[shards];

        // Равномерно делим ёмкость; остаток раздаём первым шардам.
        // Сумма ёмкостей шардов == capacity.
        var baseCapacity = capacity / shards;
        var remainder = capacity % shards;
        for (var i = 0; i < shards; i++)
            _shards[i] = new LruCache<TKey, TValue>(baseCapacity + (i < remainder ? 1 : 0));
    }

    public int ShardCount => _shards.Length;

    public int Count
    {
        get
        {
            var total = 0;
            foreach (var shard in _shards)
                total += shard.Count;
            return total;
        }
    }

    public bool TryGet(TKey key, out TValue value) => GetShard(key).TryGet(key, out value);

    public void Put(TKey key, TValue value) => GetShard(key).Put(key, value);

    private LruCache<TKey, TValue> GetShard(TKey key)
    {
        // & int.MaxValue — убираем знак: GetHashCode может быть отрицательным,
        // а отрицательный % дал бы отрицательный индекс.
        // (Math.Abs не подходит: Math.Abs(int.MinValue) бросает OverflowException.)
        var hash = _comparer.GetHashCode(key) & int.MaxValue;
        return _shards[hash % _shards.Length];
    }
}
