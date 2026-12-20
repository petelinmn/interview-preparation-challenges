using Tasks.Task1b_SimpleLru;

namespace Tasks.Tests;

public class Task1b_SimpleLruCacheTests
{
    // ------------------------------------------------------------------ базовое

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void Ctor_InvalidCapacity_Throws(int capacity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SimpleLruCache<int, string>(capacity));
    }

    [Fact]
    public void NewCache_IsEmpty()
    {
        var cache = new SimpleLruCache<int, string>(3);

        Assert.Equal(0, cache.Count);
        Assert.False(cache.TryGet(1, out _));
    }

    [Fact]
    public void Put_ThenGet_ReturnsValue()
    {
        var cache = new SimpleLruCache<string, int>(2);
        cache.Put("a", 1);

        Assert.True(cache.TryGet("a", out var value));
        Assert.Equal(1, value);
        Assert.Equal(1, cache.Count);
    }

    [Fact]
    public void NullValue_IsStoredAndReturned()
    {
        var cache = new SimpleLruCache<int, string?>(2);
        cache.Put(1, null);

        Assert.True(cache.TryGet(1, out var value));
        Assert.Null(value);
    }

    // --------------------------------------------------------------- вытеснение

    [Fact]
    public void Put_OverCapacity_EvictsOldest()
    {
        var cache = new SimpleLruCache<int, string>(2);
        cache.Put(1, "one");
        cache.Put(2, "two");
        cache.Put(3, "three");

        Assert.False(cache.TryGet(1, out _));
        Assert.True(cache.TryGet(2, out _));
        Assert.True(cache.TryGet(3, out _));
        Assert.Equal(2, cache.Count);
    }

    [Fact]
    public void Eviction_HappensInInsertionOrder_WhenNoReads()
    {
        var cache = new SimpleLruCache<int, int>(3);
        for (var i = 1; i <= 6; i++)
            cache.Put(i, i);

        // Остались только 4, 5, 6
        Assert.False(cache.TryGet(1, out _));
        Assert.False(cache.TryGet(2, out _));
        Assert.False(cache.TryGet(3, out _));
        Assert.True(cache.TryGet(4, out _));
        Assert.True(cache.TryGet(5, out _));
        Assert.True(cache.TryGet(6, out _));
    }

    [Fact]
    public void Capacity1_KeepsOnlyLast()
    {
        var cache = new SimpleLruCache<string, int>(1);
        cache.Put("a", 1);
        cache.Put("b", 2);

        Assert.False(cache.TryGet("a", out _));
        Assert.True(cache.TryGet("b", out var value));
        Assert.Equal(2, value);
        Assert.Equal(1, cache.Count);
    }

    // ------------------------------------------------------------ свежесть (LRU)

    [Fact]
    public void Get_RefreshesKey()
    {
        var cache = new SimpleLruCache<int, string>(2);
        cache.Put(1, "one");
        cache.Put(2, "two");
        cache.TryGet(1, out _);   // 1 стал самым свежим
        cache.Put(3, "three");    // вытесняется 2

        Assert.True(cache.TryGet(1, out _));
        Assert.False(cache.TryGet(2, out _));
        Assert.True(cache.TryGet(3, out _));
    }

    [Fact]
    public void Get_OfMostRecentKey_DoesNotBreakOrder()
    {
        var cache = new SimpleLruCache<int, string>(2);
        cache.Put(1, "one");
        cache.Put(2, "two");
        cache.TryGet(2, out _);   // 2 и так самый свежий
        cache.TryGet(2, out _);
        cache.Put(3, "three");    // вытесняется 1

        Assert.False(cache.TryGet(1, out _));
        Assert.True(cache.TryGet(2, out _));
        Assert.True(cache.TryGet(3, out _));
    }

    [Fact]
    public void FailedGet_DoesNotChangeOrder()
    {
        var cache = new SimpleLruCache<int, string>(2);
        cache.Put(1, "one");
        cache.Put(2, "two");
        cache.TryGet(42, out _);  // промах — ничего не меняется
        cache.Put(3, "three");    // вытесняется 1

        Assert.False(cache.TryGet(1, out _));
        Assert.True(cache.TryGet(2, out _));
        Assert.Equal(2, cache.Count);
    }

    // --------------------------------------------------------------- обновление

    [Fact]
    public void Put_ExistingKey_UpdatesValue()
    {
        var cache = new SimpleLruCache<int, string>(2);
        cache.Put(1, "one");
        cache.Put(1, "uno");

        Assert.True(cache.TryGet(1, out var value));
        Assert.Equal("uno", value);
        Assert.Equal(1, cache.Count);
    }

    [Fact]
    public void Put_ExistingKey_RefreshesKey()
    {
        var cache = new SimpleLruCache<int, string>(2);
        cache.Put(1, "one");
        cache.Put(2, "two");
        cache.Put(1, "uno");      // 1 стал самым свежим
        cache.Put(3, "three");    // вытесняется 2

        Assert.True(cache.TryGet(1, out var value));
        Assert.Equal("uno", value);
        Assert.False(cache.TryGet(2, out _));
        Assert.True(cache.TryGet(3, out _));
    }

    [Fact]
    public void Put_ExistingKey_WhenFull_DoesNotEvict()
    {
        var cache = new SimpleLruCache<int, string>(2);
        cache.Put(1, "one");
        cache.Put(2, "two");
        cache.Put(2, "dos");      // кэш полон, но ключ уже есть — вытеснять нечего

        Assert.True(cache.TryGet(1, out _));
        Assert.True(cache.TryGet(2, out var value));
        Assert.Equal("dos", value);
        Assert.Equal(2, cache.Count);
    }

    [Fact]
    public void Put_SameKeyManyTimes_KeepsSingleEntry()
    {
        var cache = new SimpleLruCache<int, int>(3);
        for (var i = 0; i < 100; i++)
            cache.Put(7, i);

        cache.Put(1, 1);
        cache.Put(2, 2);          // всего 3 ключа — ничего не вытеснено

        Assert.Equal(3, cache.Count);
        Assert.True(cache.TryGet(7, out var value));
        Assert.Equal(99, value);
    }

    // ------------------------------------------------- ключи с равенством по значению

    [Fact]
    public void StringKeys_ComparedByValue_NotByReference()
    {
        var cache = new SimpleLruCache<string, int>(2);
        var key1 = new string(['k', 'e', 'y']);
        var key2 = new string(['k', 'e', 'y']); // другой объект, то же значение

        cache.Put(key1, 1);
        cache.Put(key2, 2);

        Assert.Equal(1, cache.Count);
        Assert.True(cache.TryGet("key", out var value));
        Assert.Equal(2, value);
    }

    // --------------------------------------------------- сверка с эталонной моделью

    [Theory]
    [InlineData(1, 1)]
    [InlineData(3, 2)]
    [InlineData(10, 3)]
    [InlineData(50, 4)]
    public void RandomOperations_MatchReferenceModel(int capacity, int seed)
    {
        var cache = new SimpleLruCache<int, int>(capacity);
        var model = new NaiveLru(capacity);
        var rnd = new Random(seed);

        for (var i = 0; i < 10_000; i++)
        {
            var key = rnd.Next(0, capacity * 3);
            if (rnd.Next(2) == 0)
            {
                cache.Put(key, i);
                model.Put(key, i);
            }
            else
            {
                var expectedFound = model.TryGet(key, out var expected);
                var actualFound = cache.TryGet(key, out var actual);

                Assert.Equal(expectedFound, actualFound);
                if (expectedFound)
                    Assert.Equal(expected, actual);
            }

            Assert.Equal(model.Count, cache.Count);
        }
    }

    // ------------------------------------------------------------- производительность

    [Fact(Timeout = 5_000)]
    public async Task LargeCache_OperationsAreConstantTime()
    {
        // При O(n) на операцию (например, LinkedList.Remove(value)) это
        // ~10^10 сравнений и тест не уложится в таймаут. При O(1) — миллисекунды.
        // (async + Task.Run — потому что Timeout в xUnit работает только для async-тестов.)
        const int capacity = 100_000;
        var cache = new SimpleLruCache<int, int>(capacity);

        await Task.Run(() =>
        {
            for (var i = 0; i < capacity; i++)
                cache.Put(i, i);

            // Порядок обращений выбран "худшим" для линейного поиска с начала списка:
            // нужный ключ каждый раз оказывается в самом конце.
            for (var i = capacity - 1; i >= 0; i--)
                Assert.True(cache.TryGet(i, out _));

            for (var i = 0; i < capacity; i++)
                cache.Put(i, -i);                    // обновление существующих
        });

        Assert.Equal(capacity, cache.Count);
    }

    // Наивная O(n) модель LRU для сверки: List, где [0] — самый старый.
    private sealed class NaiveLru(int capacity)
    {
        private readonly List<(int Key, int Value)> _items = [];

        public int Count => _items.Count;

        public bool TryGet(int key, out int value)
        {
            var index = _items.FindIndex(x => x.Key == key);
            if (index < 0)
            {
                value = 0;
                return false;
            }

            var item = _items[index];
            _items.RemoveAt(index);
            _items.Add(item);
            value = item.Value;
            return true;
        }

        public void Put(int key, int value)
        {
            var index = _items.FindIndex(x => x.Key == key);
            if (index >= 0)
                _items.RemoveAt(index);
            else if (_items.Count == capacity)
                _items.RemoveAt(0);

            _items.Add((key, value));
        }
    }
}
