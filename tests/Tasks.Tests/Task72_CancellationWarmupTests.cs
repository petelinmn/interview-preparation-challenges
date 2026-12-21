using Tasks.Task72_Cancellation;

namespace Tasks.Tests;

public class Task72_CancellationWarmupTests
{
    [Fact(Timeout = 10000)]
    public async Task CountTicks_StopsOnCancel_AndReturnsCount()
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(250));

        var ticks = await CancellationWarmup.CountTicksAsync(TimeSpan.FromMilliseconds(20), cts.Token);

        Assert.InRange(ticks, 1, 13);
    }

    [Fact(Timeout = 10000)]
    public async Task CountTicks_AlreadyCancelled_ReturnsZero()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        Assert.Equal(0, await CancellationWarmup.CountTicksAsync(TimeSpan.FromMilliseconds(5), cts.Token));
    }

    [Fact]
    public void OnCancel_CallsCallbackOnce()
    {
        using var cts = new CancellationTokenSource();
        var calls = 0;
        using var registration = CancellationWarmup.OnCancel(cts.Token, () => calls++);

        Assert.Equal(0, calls);
        cts.Cancel();
        cts.Cancel();

        Assert.Equal(1, calls);
    }

    [Fact]
    public void OnCancel_DisposedRegistration_IsNotCalled()
    {
        using var cts = new CancellationTokenSource();
        var calls = 0;

        CancellationWarmup.OnCancel(cts.Token, () => calls++).Dispose();
        cts.Cancel();

        Assert.Equal(0, calls);
    }

    [Fact]
    public void OnCancel_AlreadyCancelled_CallsImmediately()
    {
        var calls = 0;

        CancellationWarmup.OnCancel(new CancellationToken(canceled: true), () => calls++);

        Assert.Equal(1, calls);
    }

    [Fact]
    public void Scope_CancelledByFirstToken()
    {
        using var a = new CancellationTokenSource();
        using var b = new CancellationTokenSource();
        using var scope = CancellationScope.Create(a.Token, b.Token, Timeout.InfiniteTimeSpan);

        Assert.False(scope.Token.IsCancellationRequested);
        a.Cancel();

        Assert.True(scope.Token.IsCancellationRequested);
        Assert.False(scope.TimedOut);
    }

    [Fact]
    public void Scope_CancelledBySecondToken()
    {
        using var a = new CancellationTokenSource();
        using var b = new CancellationTokenSource();
        using var scope = CancellationScope.Create(a.Token, b.Token, Timeout.InfiniteTimeSpan);

        b.Cancel();

        Assert.True(scope.Token.IsCancellationRequested);
        Assert.False(scope.TimedOut);
    }

    [Fact]
    public void Scope_CancelledByTimeout_AndReportsIt()
    {
        using var scope = CancellationScope.Create(default, default, TimeSpan.FromMilliseconds(50));

        Assert.True(scope.Token.WaitHandle.WaitOne(TimeSpan.FromSeconds(5)));
        Assert.True(scope.TimedOut);
    }

    [Fact]
    public void Scope_NoTimeout_NeverTimesOut()
    {
        using var scope = CancellationScope.Create(default, default, Timeout.InfiniteTimeSpan);

        Assert.False(scope.Token.WaitHandle.WaitOne(100));
        Assert.False(scope.TimedOut);
    }
}
