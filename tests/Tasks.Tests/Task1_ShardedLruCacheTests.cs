using Tasks.Task1_LruCache;

namespace Tasks.Tests;

public class Task1_ShardedLruCacheTests
{
    [Theory]
    [InlineData(0, 1)]
    [InlineData(-1, 1)]
    [InlineData(10, 0)]
    [InlineData(10, -1)]
    [InlineData(4, 5)] // шардов больше, чем ёмкость
    public void Ctor_InvalidArguments_Throws(int capacity, int shardCount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ShardedLruCache<int, string>(capacity, shardCount));
    }

    [Fact]
    public void Ctor_DefaultShardCount_NeverExceedsCapacity()
    {
        var cache = new ShardedLruCache<int, string>(1);

        Assert.Equal(1, cache.ShardCount);
    }

    [Fact]
    public void Put_ThenGet_ReturnsValue()
    {
        var cache = new ShardedLruCache<string, int>(100, shardCount: 8);
        for (var i = 0; i < 50; i++)
            cache.Put($"key{i}", i);

        for (var i = 0; i < 50; i++)
        {
            Assert.True(cache.TryGet($"key{i}", out var value));
            Assert.Equal(i, value);
        }
    }

    [Fact]
    public void Put_ExistingKey_UpdatesValue()
    {
        var cache = new ShardedLruCache<int, string>(16, shardCount: 4);
        cache.Put(1, "one");
        cache.Put(1, "uno");

        Assert.True(cache.TryGet(1, out var value));
        Assert.Equal("uno", value);
        Assert.Equal(1, cache.Count);
    }

    [Fact]
    public void Count_NeverExceedsCapacity()
    {
        const int capacity = 10;
        var cache = new ShardedLruCache<int, int>(capacity, shardCount: 3); // 4 + 3 + 3

        for (var i = 0; i < 1_000; i++)
            cache.Put(i, i);

        Assert.True(cache.Count <= capacity, $"Count = {cache.Count}");
    }

    [Fact]
    public void SingleShard_BehavesAsExactLru()
    {
        var cache = new ShardedLruCache<int, string>(2, shardCount: 1);
        cache.Put(1, "one");
        cache.Put(2, "two");
        cache.TryGet(1, out _);
        cache.Put(3, "three");

        Assert.True(cache.TryGet(1, out _));
        Assert.False(cache.TryGet(2, out _));
        Assert.True(cache.TryGet(3, out _));
    }

    [Fact]
    public void NegativeHashCode_DoesNotThrow()
    {
        var cache = new ShardedLruCache<NegativeHashKey, int>(8, shardCount: 4);
        var key = new NegativeHashKey(int.MinValue);

        cache.Put(key, 1);

        Assert.True(cache.TryGet(key, out var value));
        Assert.Equal(1, value);
    }

    [Fact]
    public async Task ConcurrentAccess_DoesNotCorruptState()
    {
        const int capacity = 100;
        var cache = new ShardedLruCache<int, int>(capacity, shardCount: 8);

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

    private sealed record NegativeHashKey(int Hash)
    {
        public override int GetHashCode() => Hash;
    }
}
