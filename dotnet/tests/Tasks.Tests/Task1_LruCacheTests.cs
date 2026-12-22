using Tasks.Task1_LruCache;

namespace Tasks.Tests;

public class Task1_LruCacheTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Ctor_InvalidCapacity_Throws(int capacity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new LruCache<int, string>(capacity));
    }

    [Fact]
    public void TryGet_MissingKey_ReturnsFalse()
    {
        var cache = new LruCache<int, string>(2);

        Assert.False(cache.TryGet(42, out _));
    }

    [Fact]
    public void Put_ThenGet_ReturnsValue()
    {
        var cache = new LruCache<int, string>(2);
        cache.Put(1, "one");

        Assert.True(cache.TryGet(1, out var value));
        Assert.Equal("one", value);
        Assert.Equal(1, cache.Count);
    }

    [Fact]
    public void Put_OverCapacity_EvictsLeastRecentlyUsed()
    {
        var cache = new LruCache<int, string>(2);
        cache.Put(1, "one");
        cache.Put(2, "two");
        cache.Put(3, "three");

        Assert.False(cache.TryGet(1, out _));
        Assert.True(cache.TryGet(2, out _));
        Assert.True(cache.TryGet(3, out _));
        Assert.Equal(2, cache.Count);
    }

    [Fact]
    public void Get_RefreshesKey()
    {
        var cache = new LruCache<int, string>(2);
        cache.Put(1, "one");
        cache.Put(2, "two");
        cache.TryGet(1, out _);   // 1 становится самым свежим
        cache.Put(3, "three");    // вытесняется 2

        Assert.True(cache.TryGet(1, out _));
        Assert.False(cache.TryGet(2, out _));
        Assert.True(cache.TryGet(3, out _));
    }

    [Fact]
    public void Put_ExistingKey_UpdatesValueAndRefreshes()
    {
        var cache = new LruCache<int, string>(2);
        cache.Put(1, "one");
        cache.Put(2, "two");
        cache.Put(1, "uno");      // обновление + 1 становится самым свежим
        cache.Put(3, "three");    // вытесняется 2

        Assert.True(cache.TryGet(1, out var value));
        Assert.Equal("uno", value);
        Assert.False(cache.TryGet(2, out _));
        Assert.Equal(2, cache.Count);
    }

    [Fact]
    public void Capacity1_Works()
    {
        var cache = new LruCache<string, int>(1);
        cache.Put("a", 1);
        cache.Put("b", 2);

        Assert.False(cache.TryGet("a", out _));
        Assert.True(cache.TryGet("b", out var value));
        Assert.Equal(2, value);
    }

    [Fact]
    public async Task ConcurrentAccess_DoesNotCorruptState()
    {
        const int capacity = 100;
        var cache = new LruCache<int, int>(capacity);

        var workers = Enumerable.Range(0, Environment.ProcessorCount * 2).Select(w => Task.Run(() =>
        {
            var rnd = new Random(w);
            for (var i = 0; i < 50_000; i++)
            {
                var key = rnd.Next(0, 500);
                if (rnd.Next(2) == 0)
                    cache.Put(key, key * 10);
                else if (cache.TryGet(key, out var v))
                    Assert.Equal(key * 10, v);
            }
        }));

        await Task.WhenAll(workers);

        Assert.True(cache.Count <= capacity, $"Count = {cache.Count}, capacity = {capacity}");
    }
}
