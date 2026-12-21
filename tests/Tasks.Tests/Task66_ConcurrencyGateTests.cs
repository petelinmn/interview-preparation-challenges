using Tasks.Task66_Semaphore;

namespace Tasks.Tests;

public class Task66_ConcurrencyGateTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void InvalidLimit_Throws(int max) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new ConcurrencyGate(max));

    [Fact(Timeout = 10000)]
    public async Task NeverExceedsLimit_AndReachesIt()
    {
        var gate = new ConcurrencyGate(3);
        var current = 0;
        var peak = 0;

        var tasks = Enumerable.Range(0, 12).Select(_ => gate.RunAsync(async () =>
        {
            var now = Interlocked.Increment(ref current);
            int seen;
            while (now > (seen = Volatile.Read(ref peak)) && Interlocked.CompareExchange(ref peak, now, seen) != seen) { }

            await Task.Delay(40);
            Interlocked.Decrement(ref current);
            return 1;
        }));

        var results = await Task.WhenAll(tasks);

        Assert.Equal(12, results.Sum());
        Assert.Equal(3, peak);
        Assert.Equal(0, gate.Running);
    }

    [Fact(Timeout = 10000)]
    public async Task ReturnsResultOfWork()
    {
        var gate = new ConcurrencyGate(1);

        Assert.Equal("ok", await gate.RunAsync(() => Task.FromResult("ok")));
    }

    [Fact(Timeout = 10000)]
    public async Task ExceptionInWork_ReleasesSlot()
    {
        var gate = new ConcurrencyGate(1);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => gate.RunAsync<int>(() => throw new InvalidOperationException("boom")));

        var second = await gate.RunAsync(() => Task.FromResult(7)).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(7, second);
    }

    [Fact(Timeout = 10000)]
    public async Task CancelledWaiter_DoesNotRunAndDoesNotAddSlots()
    {
        var gate = new ConcurrencyGate(1);
        var release = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var holder = gate.RunAsync(() => release.Task);

        using var cts = new CancellationTokenSource();
        var started = false;
        var waiter = gate.RunAsync(() =>
        {
            started = true;
            return Task.FromResult(0);
        }, cts.Token);

        await Task.Delay(50);
        Assert.False(waiter.IsCompleted);
        Assert.Equal(1, gate.Running);

        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiter);
        Assert.False(started);

        release.SetResult(1);
        await holder;
        Assert.Equal(0, gate.Running);

        // лимит по-прежнему 1: вторая операция должна ждать первую
        var hold2 = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var first = gate.RunAsync(() => hold2.Task);
        var secondStarted = false;
        var second = gate.RunAsync(() =>
        {
            secondStarted = true;
            return Task.FromResult(0);
        });

        await Task.Delay(100);
        Assert.False(secondStarted);

        hold2.SetResult(1);
        await Task.WhenAll(first, second);
        Assert.True(secondStarted);
    }
}
