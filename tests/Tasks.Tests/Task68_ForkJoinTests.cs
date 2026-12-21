using Tasks.Task68_Countdown;

namespace Tasks.Tests;

public class Task68_ForkJoinTests
{
    [Fact]
    public void RunAll_RunsEveryAction()
    {
        var counter = 0;
        var actions = Enumerable.Range(0, 5).Select(_ => (Action)(() => Interlocked.Increment(ref counter))).ToList();

        ForkJoin.RunAll(actions);

        Assert.Equal(5, counter);
    }

    [Fact]
    public void RunAll_WaitsForTheSlowest()
    {
        var finished = false;
        List<Action> actions =
        [
            () => { },
            () =>
            {
                Thread.Sleep(200);
                finished = true;
            },
        ];

        ForkJoin.RunAll(actions);

        Assert.True(finished);
    }

    [Fact]
    public void RunAll_EmptyList_ReturnsImmediately() => ForkJoin.RunAll([]);

    [Fact]
    public void RunAll_RunsActionsConcurrently()
    {
        var running = 0;
        var sawAll = 0;
        var actions = Enumerable.Range(0, 3).Select(_ => (Action)(() =>
        {
            Interlocked.Increment(ref running);
            var ok = SpinWait.SpinUntil(() => Volatile.Read(ref running) == 3, TimeSpan.FromSeconds(10));
            if (ok) Interlocked.Increment(ref sawAll);
        })).ToList();

        ThreadPool.GetMinThreads(out var worker, out var io);
        ThreadPool.SetMinThreads(Math.Max(worker, 8), io);

        ForkJoin.RunAll(actions);

        Assert.Equal(3, sawAll);
    }

    [Fact]
    public void RunAll_CollectsAllExceptions_AndStillRunsOthers()
    {
        var ran = 0;
        List<Action> actions =
        [
            () => throw new InvalidOperationException("a"),
            () => Interlocked.Increment(ref ran),
            () => throw new ArgumentException("b"),
        ];

        var ex = Assert.Throws<AggregateException>(() => ForkJoin.RunAll(actions));

        Assert.Equal(2, ex.InnerExceptions.Count);
        Assert.Contains(ex.InnerExceptions, e => e is InvalidOperationException);
        Assert.Contains(ex.InnerExceptions, e => e is ArgumentException);
        Assert.Equal(1, ran);
    }

    [Fact]
    public void NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => ForkJoin.RunAll(null!));
        Assert.Throws<ArgumentNullException>(() => ForkJoin.RunAll([null!]));
    }

    [Fact]
    public void TryRunAll_ReturnsFalseOnTimeout()
    {
        List<Action> actions = [() => Thread.Sleep(600)];

        Assert.False(ForkJoin.TryRunAll(actions, TimeSpan.FromMilliseconds(50)));
    }

    [Fact]
    public void TryRunAll_ReturnsTrueWhenAllFinish()
    {
        var counter = 0;
        List<Action> actions = [() => Interlocked.Increment(ref counter), () => Interlocked.Increment(ref counter)];

        Assert.True(ForkJoin.TryRunAll(actions, TimeSpan.FromSeconds(5)));
        Assert.Equal(2, counter);
    }
}
