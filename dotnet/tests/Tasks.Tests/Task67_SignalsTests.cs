using Tasks.Task67_Events;

namespace Tasks.Tests;

public class Task67_SignalsTests
{
    private static readonly TimeSpan Short = TimeSpan.FromMilliseconds(80);
    private static readonly TimeSpan Long = TimeSpan.FromSeconds(5);

    [Fact]
    public void Gate_StartsClosed_AndTimesOut()
    {
        using var gate = new StartGate();

        Assert.False(gate.IsOpen);
        Assert.False(gate.Wait(Short));
    }

    [Fact]
    public void Gate_StaysOpenAfterOpen()
    {
        using var gate = new StartGate();
        gate.Open();

        Assert.True(gate.IsOpen);
        Assert.True(gate.Wait(Short));
        Assert.True(gate.Wait(Short));
    }

    [Fact]
    public void Gate_ReleasesAllWaiters()
    {
        using var gate = new StartGate();
        var waiters = Enumerable.Range(0, 4)
            .Select(_ => Task.Factory.StartNew(() => gate.Wait(Long), TaskCreationOptions.LongRunning))
            .ToArray();

        Thread.Sleep(100);
        gate.Open();

        Assert.True(Task.WaitAll(waiters, Long));
        Assert.All(waiters, w => Assert.True(w.Result));
    }

    [Fact]
    public void Gate_ResetClosesAgain()
    {
        using var gate = new StartGate();
        gate.Open();
        gate.Reset();

        Assert.False(gate.IsOpen);
        Assert.False(gate.Wait(Short));
    }

    [Fact]
    public void Turnstile_SignalThenWait_PassesOnce()
    {
        using var turnstile = new Turnstile();
        turnstile.Signal();

        Assert.True(turnstile.Wait(Short));
        Assert.False(turnstile.Wait(Short));
    }

    [Fact]
    public void Turnstile_TwoSignalsWithoutWaiters_AreOnePass()
    {
        using var turnstile = new Turnstile();
        turnstile.Signal();
        turnstile.Signal();

        Assert.True(turnstile.Wait(Short));
        Assert.False(turnstile.Wait(Short));
    }

    [Fact]
    public void Turnstile_OneSignal_ReleasesExactlyOneOfManyWaiters()
    {
        using var turnstile = new Turnstile();
        var waiters = Enumerable.Range(0, 3)
            .Select(_ => Task.Factory.StartNew(() => turnstile.Wait(TimeSpan.FromMilliseconds(500)), TaskCreationOptions.LongRunning))
            .ToArray();

        Thread.Sleep(100);
        turnstile.Signal();

        Assert.True(Task.WaitAll(waiters, Long));
        Assert.Equal(1, waiters.Count(w => w.Result));
    }
}
