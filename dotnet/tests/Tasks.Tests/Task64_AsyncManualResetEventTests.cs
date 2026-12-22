using Tasks.Task64_AsyncEvent;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task64_AsyncManualResetEventTests
{
    private const int TimeoutMs = 10_000;
    private static readonly TimeSpan Short = TestWait.Short;

    [Fact(Timeout = TimeoutMs)]
    public async Task InitialState_Controls_IsSet_AndWait()
    {
        var unset = new AsyncManualResetEvent();
        var set = new AsyncManualResetEvent(true);

        Assert.False(unset.IsSet);
        Assert.False(unset.WaitAsync().IsCompleted);
        Assert.True(set.IsSet);
        await set.WaitAsync().WaitAsync(Short);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Set_ReleasesAllWaiters()
    {
        var ev = new AsyncManualResetEvent();
        var waiters = Enumerable.Range(0, 50).Select(_ => ev.WaitAsync()).ToList();

        Assert.All(waiters, w => Assert.False(w.IsCompleted));
        ev.Set();

        await Task.WhenAll(waiters).WaitAsync(Short);
        Assert.True(ev.IsSet);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task WhileSet_WaitCompletesImmediately_UntilReset()
    {
        var ev = new AsyncManualResetEvent();
        ev.Set();
        ev.Set();

        Assert.True(ev.WaitAsync().IsCompleted);
        Assert.True(ev.WaitAsync().IsCompleted);

        ev.Reset();
        var waiter = ev.WaitAsync();
        await Task.Delay(50);

        Assert.False(ev.IsSet);
        Assert.False(waiter.IsCompleted);

        ev.Set();
        await waiter.WaitAsync(Short);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Reset_DoesNotAffectAlreadyReleasedWaiters()
    {
        var ev = new AsyncManualResetEvent();
        var released = ev.WaitAsync();
        ev.Set();
        ev.Reset();

        await released.WaitAsync(Short);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Reset_WhenAlreadyUnset_KeepsCurrentWaiters()
    {
        var ev = new AsyncManualResetEvent();
        var waiter = ev.WaitAsync();

        ev.Reset();
        ev.Reset();
        ev.Set();

        await waiter.WaitAsync(Short);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Cancellation_AffectsOnlyThatWaiter()
    {
        var ev = new AsyncManualResetEvent();
        using var cts = new CancellationTokenSource();
        var impatient = ev.WaitAsync(cts.Token);
        var patient = ev.WaitAsync();

        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => impatient.WaitAsync(Short));
        Assert.False(patient.IsCompleted);
        ev.Set();
        await patient.WaitAsync(Short);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AlreadyCanceledToken_WhenUnset_IsCanceled_ButWhenSet_Succeeds()
    {
        var ev = new AsyncManualResetEvent();
        var canceled = new CancellationToken(canceled: true);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ev.WaitAsync(canceled));

        ev.Set();
        await ev.WaitAsync(canceled).WaitAsync(Short);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Continuations_DoNotRunInsideSet()
    {
        var ev = new AsyncManualResetEvent();
        var setThreadId = -1;
        var continuation = ev.WaitAsync().ContinueWith(
            _ => Environment.CurrentManagedThreadId == setThreadId,
            TaskContinuationOptions.ExecuteSynchronously);

        // Отдельный поток: он не вернётся в пул и не сможет "случайно" подобрать продолжение.
        var thread = new Thread(() =>
        {
            setThreadId = Environment.CurrentManagedThreadId;
            ev.Set();
        });
        thread.Start();
        thread.Join();

        Assert.False(await continuation.WaitAsync(Short), "continuation ran inside Set()");
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ManyThreads_SetAndWait_Concurrently()
    {
        var ev = new AsyncManualResetEvent();
        var waiters = Enumerable.Range(0, 200).Select(_ => Task.Run(() => ev.WaitAsync())).ToList();

        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() =>
        {
            for (var i = 0; i < 1_000; i++) ev.Set();
        })));

        await Task.WhenAll(waiters).WaitAsync(Short);
    }
}
