using Tasks.Task9_KeyedLock;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task9_KeyedAsyncLockTests
{
    private const int TimeoutMs = 10_000;
    private static readonly TimeSpan Short = TestWait.Short;

    // Сколько ждать, чтобы убедиться, что задача НЕ завершилась
    private static Task NotTooLong() => Task.Delay(100);

    // --------------------------------------------------------------- базовое

    [Fact]
    public void NewLock_HasNoActiveKeys()
    {
        var keyed = new KeyedAsyncLock<string>();

        Assert.Equal(0, keyed.ActiveKeyCount);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FreeKey_IsAcquiredImmediately()
    {
        var keyed = new KeyedAsyncLock<string>();

        var task = keyed.LockAsync("acc-1");

        Assert.True(task.IsCompletedSuccessfully);
        (await task).Dispose();
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SameKey_SecondCallerWaits_UntilFirstReleases()
    {
        var keyed = new KeyedAsyncLock<string>();
        var first = await keyed.LockAsync("acc-1");

        var second = keyed.LockAsync("acc-1");
        await NotTooLong();
        Assert.False(second.IsCompleted);

        first.Dispose();

        (await second.WaitAsync(Short)).Dispose();
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task DifferentKeys_DoNotBlockEachOther()
    {
        var keyed = new KeyedAsyncLock<string>();
        using var a = await keyed.LockAsync("acc-1");

        var b = keyed.LockAsync("acc-2");

        Assert.True(b.IsCompletedSuccessfully);
        (await b).Dispose();
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task KeysAreComparedByValue()
    {
        var keyed = new KeyedAsyncLock<string>();
        using var first = await keyed.LockAsync(new string(['a', 'c', 'c']));

        var second = keyed.LockAsync(new string(['a', 'c', 'c'])); // другой объект, тот же ключ
        await NotTooLong();

        Assert.False(second.IsCompleted);
        first.Dispose();
        (await second.WaitAsync(Short)).Dispose();
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task MutualExclusion_ManyCallersSameKey()
    {
        var keyed = new KeyedAsyncLock<int>();
        var inside = 0;
        var maxInside = 0;
        var counter = 0;

        var callers = Enumerable.Range(0, 200).Select(_ => Task.Run(async () =>
        {
            using (await keyed.LockAsync(42))
            {
                var now = Interlocked.Increment(ref inside);
                if (now > Volatile.Read(ref maxInside))
                    Interlocked.Exchange(ref maxInside, now);

                // Неатомарный read-modify-write с await посередине: без блокировки потеряются инкременты
                var value = counter;
                await Task.Yield();
                counter = value + 1;

                Interlocked.Decrement(ref inside);
            }
        }));

        await Task.WhenAll(callers).WaitAsync(Short);

        Assert.Equal(1, maxInside);
        Assert.Equal(200, counter);
        Assert.Equal(0, keyed.ActiveKeyCount);
    }

    // --------------------------------------------------------------- Dispose

    [Fact(Timeout = TimeoutMs)]
    public async Task DoubleDispose_DoesNotReleaseSomeoneElsesLock()
    {
        var keyed = new KeyedAsyncLock<string>();
        var first = await keyed.LockAsync("acc-1");
        var second = keyed.LockAsync("acc-1");
        var third = keyed.LockAsync("acc-1");

        first.Dispose();
        var secondHandle = await second.WaitAsync(Short); // теперь держит второй

        first.Dispose();                                  // повторно — ничего не должно случиться
        await NotTooLong();
        Assert.False(third.IsCompleted, "second Dispose released a lock held by another caller");

        secondHandle.Dispose();
        (await third.WaitAsync(Short)).Dispose();
        Assert.Equal(0, keyed.ActiveKeyCount);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Release_FromAnotherThread_Works()
    {
        var keyed = new KeyedAsyncLock<string>();
        var handle = await keyed.LockAsync("acc-1");

        await Task.Run(() => handle.Dispose());

        (await keyed.LockAsync("acc-1").WaitAsync(Short)).Dispose();
    }

    // ------------------------------------------------- утечка памяти (ключи)

    [Fact(Timeout = TimeoutMs)]
    public async Task ActiveKeyCount_TracksHoldersAndWaiters()
    {
        var keyed = new KeyedAsyncLock<string>();

        var a = await keyed.LockAsync("a");
        Assert.Equal(1, keyed.ActiveKeyCount);

        var b = await keyed.LockAsync("b");
        Assert.Equal(2, keyed.ActiveKeyCount);

        var aWaiter = keyed.LockAsync("a");
        Assert.Equal(2, keyed.ActiveKeyCount);   // тот же ключ — не новый

        a.Dispose();
        var a2 = await aWaiter.WaitAsync(Short);
        Assert.Equal(2, keyed.ActiveKeyCount);   // "a" всё ещё занят ждавшим

        a2.Dispose();
        Assert.Equal(1, keyed.ActiveKeyCount);

        b.Dispose();
        Assert.Equal(0, keyed.ActiveKeyCount);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ManyDistinctKeys_AreNotRetained()
    {
        var keyed = new KeyedAsyncLock<int>();

        for (var i = 0; i < 10_000; i++)
            (await keyed.LockAsync(i)).Dispose();

        Assert.Equal(0, keyed.ActiveKeyCount);
    }

    // ------------------------------------------------------------------ отмена

    [Fact(Timeout = TimeoutMs)]
    public async Task AlreadyCanceledToken_Throws_AndDoesNotLeak()
    {
        var keyed = new KeyedAsyncLock<string>();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            keyed.LockAsync("acc-1", new CancellationToken(canceled: true)));

        Assert.Equal(0, keyed.ActiveKeyCount);
        (await keyed.LockAsync("acc-1").WaitAsync(Short)).Dispose();
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CanceledWaiter_DoesNotAcquire_AndDoesNotLeak()
    {
        var keyed = new KeyedAsyncLock<string>();
        var holder = await keyed.LockAsync("acc-1");
        using var cts = new CancellationTokenSource();

        var waiter = keyed.LockAsync("acc-1", cts.Token);
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiter.WaitAsync(Short));

        Assert.Equal(1, keyed.ActiveKeyCount);   // ключ держит только holder

        holder.Dispose();
        Assert.Equal(0, keyed.ActiveKeyCount);

        // Отменённый ждущий не "съел" блокировку — она свободна
        var next = keyed.LockAsync("acc-1");
        Assert.True(next.IsCompletedSuccessfully);
        (await next).Dispose();
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CanceledWaiter_InTheMiddle_OthersStillGetLockInTurn()
    {
        var keyed = new KeyedAsyncLock<string>();
        var holder = await keyed.LockAsync("k");
        using var cts = new CancellationTokenSource();

        var canceled = keyed.LockAsync("k", cts.Token);
        var patient = keyed.LockAsync("k");
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => canceled.WaitAsync(Short));

        holder.Dispose();
        (await patient.WaitAsync(Short)).Dispose();
        Assert.Equal(0, keyed.ActiveKeyCount);
    }

    // ---------------------------------------------------------------- стресс

    [Fact(Timeout = 20_000)]
    public async Task Stress_ManyKeys_ExclusionPerKey_NoLeaks()
    {
        const int keys = 20;
        const int callers = 4_000;
        var keyed = new KeyedAsyncLock<int>();
        var counters = new int[keys];
        var inside = new int[keys];
        var violations = 0;

        var tasks = Enumerable.Range(0, callers).Select(i => Task.Run(async () =>
        {
            var key = i % keys;
            using var cts = new CancellationTokenSource();
            if (i % 7 == 0)
                cts.CancelAfter(1); // часть ожиданий отменяется

            IDisposable handle;
            try
            {
                handle = await keyed.LockAsync(key, cts.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            using (handle)
            {
                if (Interlocked.Increment(ref inside[key]) != 1)
                    Interlocked.Increment(ref violations);

                var value = counters[key];
                if (i % 3 == 0)
                    await Task.Yield();
                counters[key] = value + 1;

                Interlocked.Decrement(ref inside[key]);
            }
        })).ToArray();

        await Task.WhenAll(tasks).WaitAsync(TimeSpan.FromSeconds(15));

        Assert.Equal(0, violations);
        Assert.Equal(0, keyed.ActiveKeyCount);
        Assert.InRange(counters.Sum(), callers - callers / 7 - 1, callers);
    }
}
