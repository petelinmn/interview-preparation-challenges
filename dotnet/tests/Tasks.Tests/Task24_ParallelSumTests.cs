using Tasks.Task24_ParallelSum;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task24_ParallelSumTests
{
    private const int TimeoutMs = 15_000;

    [Fact]
    public void InvalidArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => ParallelSum.Sum(null!, x => x, 1));
        Assert.Throws<ArgumentNullException>(() => ParallelSum.Sum([1], null!, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => ParallelSum.Sum([1], x => x, 0));
    }

    [Fact]
    public void Empty_IsZero() => Assert.Equal(0, ParallelSum.Sum([], x => x, 4));

    [Fact]
    public void LargeInput_NoLostUpdates_EachItemOnce()
    {
        const int count = 1_000_000;
        var calls = 0;

        var sum = ParallelSum.Sum(
            Enumerable.Range(1, count).ToArray(),
            x => { Interlocked.Increment(ref calls); return x; },
            maxDegree: 8);

        Assert.Equal((long)count * (count + 1) / 2, sum);
        Assert.Equal(count, calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task RunsInParallel() => await Task.Run(() =>
    {
        using var barrier = new Barrier(2);

        var sum = ParallelSum.Sum(
            [1, 2],
            x => barrier.SignalAndWait(TestWait.Short) ? x : throw new TimeoutException("not parallel"),
            maxDegree: 2);

        Assert.Equal(3, sum);
    });

    [Fact]
    public void RespectsMaxDegree()
    {
        var active = 0;
        var exceeded = false;

        ParallelSum.Sum(
            Enumerable.Range(0, 200).ToArray(),
            x =>
            {
                if (Interlocked.Increment(ref active) > 2) exceeded = true;
                Thread.SpinWait(10_000);
                Interlocked.Decrement(ref active);
                return x;
            },
            maxDegree: 2);

        Assert.False(exceeded);
    }

    [Fact]
    public void SelectorError_IsAggregated()
    {
        var ex = Assert.Throws<AggregateException>(
            () => ParallelSum.Sum([1, 2, 3], _ => throw new FormatException(), 2));

        Assert.All(ex.InnerExceptions, e => Assert.IsType<FormatException>(e));
    }

    [Fact]
    public void Cancellation_Throws()
    {
        Assert.ThrowsAny<OperationCanceledException>(
            () => ParallelSum.Sum([1, 2, 3], x => x, 2, new CancellationToken(canceled: true)));
    }
}
