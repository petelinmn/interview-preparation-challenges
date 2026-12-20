using Tasks.Task2_AsyncCache;

namespace Tasks.Tests;

public class Task2_AsyncCacheTests
{
    private const int TimeoutMs = 10_000;
    private static readonly TimeSpan Ttl = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan Short = TimeSpan.FromSeconds(5); // "не должно висеть дольше"

    private readonly ManualTimeProvider _time = new();

    private AsyncCache<string, int> CreateCache() => new(Ttl, _time);

    // ------------------------------------------------------------- аргументы

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Ctor_InvalidTtl_Throws(int seconds)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new AsyncCache<string, int>(TimeSpan.FromSeconds(seconds)));
    }

    [Fact]
    public async Task GetOrAdd_NullFactory_Throws()
    {
        var cache = CreateCache();

        await Assert.ThrowsAsync<ArgumentNullException>(() => cache.GetOrAddAsync("k", null!));
    }

    // ------------------------------------------------------------ базовое кэширование

    [Fact(Timeout = TimeoutMs)]
    public async Task FirstCall_InvokesFactoryWithKey()
    {
        var cache = CreateCache();
        string? receivedKey = null;

        var value = await cache.GetOrAddAsync("answer", k => { receivedKey = k; return Task.FromResult(42); });

        Assert.Equal(42, value);
        Assert.Equal("answer", receivedKey);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SecondCall_ReturnsCachedValue_WithoutCallingFactory()
    {
        var cache = CreateCache();
        var calls = 0;
        Task<int> Factory(string _) => Task.FromResult(Interlocked.Increment(ref calls));

        var first = await cache.GetOrAddAsync("k", Factory);
        var second = await cache.GetOrAddAsync("k", Factory);

        Assert.Equal(1, first);
        Assert.Equal(1, second);
        Assert.Equal(1, calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task DifferentKeys_AreCachedIndependently()
    {
        var cache = CreateCache();

        var a = await cache.GetOrAddAsync("a", _ => Task.FromResult(1));
        var b = await cache.GetOrAddAsync("b", _ => Task.FromResult(2));
        var a2 = await cache.GetOrAddAsync("a", _ => Task.FromResult(-1));

        Assert.Equal(1, a);
        Assert.Equal(2, b);
        Assert.Equal(1, a2);
    }

    // ------------------------------------------------------------ cache stampede

    [Fact(Timeout = TimeoutMs)]
    public async Task ConcurrentCalls_ForSameKey_InvokeFactoryOnce()
    {
        var cache = CreateCache();
        var gate = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;

        async Task<int> Factory(string _)
        {
            Interlocked.Increment(ref calls);
            return await gate.Task;
        }

        // 100 параллельных запросов, пока фабрика "висит"
        var callers = Enumerable.Range(0, 100)
            .Select(_ => Task.Run(() => cache.GetOrAddAsync("rate", Factory)))
            .ToArray();

        await WaitUntil(() => Volatile.Read(ref calls) > 0);
        await Task.Delay(100); // даём остальным вызовам шанс (ошибочно) вызвать фабрику

        gate.SetResult(7);
        var results = await Task.WhenAll(callers).WaitAsync(Short);

        Assert.Equal(1, calls);
        Assert.All(results, r => Assert.Equal(7, r));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SlowFactory_ForOneKey_DoesNotBlockOtherKeys()
    {
        var cache = CreateCache();
        var gate = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);

        var slow = cache.GetOrAddAsync("slow", _ => gate.Task);

        // "fast" должен получиться, пока "slow" ещё висит
        var fast = await cache.GetOrAddAsync("fast", _ => Task.FromResult(2)).WaitAsync(Short);

        Assert.Equal(2, fast);
        Assert.False(slow.IsCompleted);

        gate.SetResult(1);
        Assert.Equal(1, await slow.WaitAsync(Short));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Factory_CanUseCacheForAnotherKey_WithoutDeadlock()
    {
        var cache = CreateCache();

        var total = await cache.GetOrAddAsync("total", async _ =>
        {
            var a = await cache.GetOrAddAsync("a", _ => Task.FromResult(10));
            var b = await cache.GetOrAddAsync("b", async _ => { await Task.Yield(); return 32; });
            return a + b;
        }).WaitAsync(Short);

        Assert.Equal(42, total);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Stress_ManyKeysManyCallers_FactoryCalledOncePerKey()
    {
        var cache = new AsyncCache<int, int>(Ttl, _time);
        const int keys = 50;
        var callsPerKey = new int[keys];

        async Task<int> Factory(int key)
        {
            Interlocked.Increment(ref callsPerKey[key]);
            await Task.Delay(10);
            return key * 10;
        }

        var callers = Enumerable.Range(0, 2_000)
            .Select(i => Task.Run(async () =>
            {
                var key = i % keys;
                Assert.Equal(key * 10, await cache.GetOrAddAsync(key, Factory));
            }))
            .ToArray();

        await Task.WhenAll(callers).WaitAsync(Short);

        Assert.All(callsPerKey, c => Assert.Equal(1, c));
    }

    // ------------------------------------------------------------------ ошибки

    [Fact(Timeout = TimeoutMs)]
    public async Task FactoryException_IsPropagated_AndNotCached()
    {
        var cache = CreateCache();
        var calls = 0;

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            cache.GetOrAddAsync("k", async _ =>
            {
                Interlocked.Increment(ref calls);
                await Task.Yield();
                throw new InvalidOperationException("boom");
            }));
        Assert.Equal("boom", ex.Message);

        // Следующий вызов должен снова пойти в фабрику и закэшировать успешный результат
        var value = await cache.GetOrAddAsync("k", _ => { Interlocked.Increment(ref calls); return Task.FromResult(5); });

        Assert.Equal(5, value);
        Assert.Equal(2, calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FactoryException_IsReceivedByAllConcurrentWaiters()
    {
        var cache = CreateCache();
        var gate = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;

        async Task<int> Factory(string _)
        {
            Interlocked.Increment(ref calls);
            return await gate.Task;
        }

        var callers = Enumerable.Range(0, 20)
            .Select(_ => Task.Run(() => cache.GetOrAddAsync("k", Factory)))
            .ToArray();

        await WaitUntil(() => Volatile.Read(ref calls) > 0);
        await Task.Delay(100);
        gate.SetException(new TimeoutException("upstream timeout"));

        foreach (var caller in callers)
            await Assert.ThrowsAsync<TimeoutException>(() => caller.WaitAsync(Short));

        Assert.Equal(1, calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FactoryThrowingSynchronously_IsPropagated_AndNotCached()
    {
        var cache = CreateCache();

        // Фабрика бросает ДО того, как вернула Task (не async-метод)
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            cache.GetOrAddAsync("k", _ => throw new InvalidOperationException("sync boom")));

        var value = await cache.GetOrAddAsync("k", _ => Task.FromResult(5)).WaitAsync(Short);
        Assert.Equal(5, value);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CanceledFactoryTask_IsPropagated_AndNotCached()
    {
        var cache = CreateCache();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            cache.GetOrAddAsync("k", _ => Task.FromCanceled<int>(new CancellationToken(canceled: true))));

        var value = await cache.GetOrAddAsync("k", _ => Task.FromResult(5)).WaitAsync(Short);
        Assert.Equal(5, value);
    }

    // ------------------------------------------------------------------ TTL

    [Fact(Timeout = TimeoutMs)]
    public async Task Value_IsCached_UntilTtlExpires()
    {
        var cache = CreateCache();
        var calls = 0;
        Task<int> Factory(string _) => Task.FromResult(Interlocked.Increment(ref calls));

        await cache.GetOrAddAsync("k", Factory);

        _time.Advance(Ttl - TimeSpan.FromMilliseconds(1));
        Assert.Equal(1, await cache.GetOrAddAsync("k", Factory)); // ещё свежее

        _time.Advance(TimeSpan.FromMilliseconds(1));              // ровно ttl — протухло
        Assert.Equal(2, await cache.GetOrAddAsync("k", Factory));
        Assert.Equal(2, calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task RefreshedValue_GetsNewTtl()
    {
        var cache = CreateCache();
        var calls = 0;
        Task<int> Factory(string _) => Task.FromResult(Interlocked.Increment(ref calls));

        await cache.GetOrAddAsync("k", Factory);
        _time.Advance(Ttl);
        await cache.GetOrAddAsync("k", Factory);                  // обновили, calls = 2

        _time.Advance(Ttl - TimeSpan.FromMilliseconds(1));
        Assert.Equal(2, await cache.GetOrAddAsync("k", Factory)); // новое значение ещё свежее
        Assert.Equal(2, calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Ttl_IsCountedFromFactoryCompletion_NotFromStart()
    {
        var cache = CreateCache();
        var gate = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;

        var pending = cache.GetOrAddAsync("k", async _ =>
        {
            Interlocked.Increment(ref calls);
            return await gate.Task;
        });

        _time.Advance(Ttl * 2);  // фабрика работала дольше, чем ttl
        gate.SetResult(1);
        await pending.WaitAsync(Short);

        // Значение только что получено — оно свежее
        var value = await cache.GetOrAddAsync("k", _ => { Interlocked.Increment(ref calls); return Task.FromResult(-1); });

        Assert.Equal(1, value);
        Assert.Equal(1, calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ExpiredValue_ConcurrentRefresh_InvokesFactoryOnce()
    {
        // Самый частый сценарий stampede: значение протухло под нагрузкой.
        var cache = CreateCache();
        await cache.GetOrAddAsync("k", _ => Task.FromResult(0));
        _time.Advance(Ttl);

        var gate = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;

        async Task<int> Factory(string _)
        {
            Interlocked.Increment(ref calls);
            return await gate.Task;
        }

        var callers = Enumerable.Range(0, 100)
            .Select(_ => Task.Run(() => cache.GetOrAddAsync("k", Factory)))
            .ToArray();

        await WaitUntil(() => Volatile.Read(ref calls) > 0);
        await Task.Delay(100);
        gate.SetResult(1);

        var results = await Task.WhenAll(callers).WaitAsync(Short);

        Assert.Equal(1, calls);
        Assert.All(results, r => Assert.Equal(1, r));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task DefaultTimeProvider_IsUsedWhenNotSpecified()
    {
        var cache = new AsyncCache<string, int>(TimeSpan.FromMinutes(5));
        var calls = 0;
        Task<int> Factory(string _) => Task.FromResult(Interlocked.Increment(ref calls));

        await cache.GetOrAddAsync("k", Factory);
        await cache.GetOrAddAsync("k", Factory);

        Assert.Equal(1, calls);
    }

    // ------------------------------------------------------------ отмена

    [Fact(Timeout = TimeoutMs)]
    public async Task AlreadyCanceledToken_ThrowsImmediately_WithoutCallingFactory()
    {
        var cache = CreateCache();
        var calls = 0;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            cache.GetOrAddAsync("k", _ => Task.FromResult(Interlocked.Increment(ref calls)), new CancellationToken(canceled: true)));

        Assert.Equal(0, calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CallerCancellation_StopsOnlyThatCaller_FactoryKeepsRunningForOthers()
    {
        var cache = CreateCache();
        var gate = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;

        async Task<int> Factory(string _)
        {
            Interlocked.Increment(ref calls);
            return await gate.Task;
        }

        using var cts = new CancellationTokenSource();
        var impatient = cache.GetOrAddAsync("k", Factory, cts.Token);
        var patient = cache.GetOrAddAsync("k", Factory);

        cts.Cancel();

        // Нетерпеливый вызов завершается сразу, не дожидаясь фабрики
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => impatient.WaitAsync(Short));
        Assert.False(patient.IsCompleted);

        gate.SetResult(9);
        Assert.Equal(9, await patient.WaitAsync(Short));

        // И значение закэшировалось — фабрика не вызывается повторно
        Assert.Equal(9, await cache.GetOrAddAsync("k", Factory));
        Assert.Equal(1, calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FirstCallerCancellation_DoesNotCancelSharedFactory()
    {
        // Отменил именно тот, кто ЗАПУСТИЛ фабрику — остальные всё равно получают значение.
        var cache = CreateCache();
        var gate = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);

        using var cts = new CancellationTokenSource();
        var starter = cache.GetOrAddAsync("k", _ => gate.Task, cts.Token);
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => starter.WaitAsync(Short));

        var follower = cache.GetOrAddAsync("k", _ => Task.FromResult(-1));
        gate.SetResult(3);

        Assert.Equal(3, await follower.WaitAsync(Short));
    }

    // ------------------------------------------------------------ инвалидация

    [Fact(Timeout = TimeoutMs)]
    public async Task TryRemove_InvalidatesValue()
    {
        var cache = CreateCache();
        var calls = 0;
        Task<int> Factory(string _) => Task.FromResult(Interlocked.Increment(ref calls));

        await cache.GetOrAddAsync("k", Factory);

        Assert.True(cache.TryRemove("k"));
        Assert.False(cache.TryRemove("k"));
        Assert.False(cache.TryRemove("missing"));

        Assert.Equal(2, await cache.GetOrAddAsync("k", Factory));
    }

    // ------------------------------------------------------------ helpers

    private static async Task WaitUntil(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow + Short;
        while (!condition())
        {
            if (DateTime.UtcNow > deadline)
                throw new TimeoutException("Condition was not met in time");
            await Task.Delay(5);
        }
    }

    /// <summary>
    /// Время, которое двигается только вручную. Поддерживает и GetUtcNow, и GetTimestamp.
    /// (В реальном проекте — FakeTimeProvider из Microsoft.Extensions.TimeProvider.Testing.)
    /// </summary>
    private sealed class ManualTimeProvider : TimeProvider
    {
        private long _ticks = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero).UtcTicks;

        public override DateTimeOffset GetUtcNow() => new(Interlocked.Read(ref _ticks), TimeSpan.Zero);

        public override long GetTimestamp() => Interlocked.Read(ref _ticks);

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public void Advance(TimeSpan delta) => Interlocked.Add(ref _ticks, delta.Ticks);
    }
}
