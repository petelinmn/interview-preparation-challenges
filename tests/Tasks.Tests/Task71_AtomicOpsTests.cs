using System.Collections.Concurrent;
using Tasks.Task71_Interlocked;

namespace Tasks.Tests;

public class Task71_AtomicOpsTests
{
    private static void RunOnThreads(int threads, Action<int> body)
    {
        using var start = new ManualResetEventSlim(false);
        var tasks = Enumerable.Range(0, threads)
            .Select(i => Task.Factory.StartNew(() =>
            {
                start.Wait();
                body(i);
            }, TaskCreationOptions.LongRunning))
            .ToArray();

        start.Set();
        Assert.True(Task.WaitAll(tasks, TimeSpan.FromSeconds(30)));
    }

    [Fact]
    public void OnceFlag_FirstWins()
    {
        var flag = new OnceFlag();

        Assert.False(flag.IsSet);
        Assert.True(flag.TrySet());
        Assert.False(flag.TrySet());
        Assert.True(flag.IsSet);
    }

    [Fact]
    public void OnceFlag_ExactlyOneWinnerUnderRace()
    {
        var flag = new OnceFlag();
        var winners = 0;

        RunOnThreads(16, _ =>
        {
            if (flag.TrySet()) Interlocked.Increment(ref winners);
        });

        Assert.Equal(1, winners);
    }

    [Fact]
    public void Stock_TakesUntilEmpty()
    {
        var stock = new Stock(2);

        Assert.True(stock.TryTake());
        Assert.True(stock.TryTake());
        Assert.False(stock.TryTake());
        Assert.Equal(0, stock.Available);

        stock.Add(1);
        Assert.True(stock.TryTake());
    }

    [Fact]
    public void Stock_InvalidArguments_Throw()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Stock(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Stock(1).Add(-1));
    }

    [Fact]
    public void Stock_NeverGoesNegative_AndSucceedsExactlyInitialTimes()
    {
        var stock = new Stock(1000);
        var taken = 0;

        RunOnThreads(8, _ =>
        {
            for (var i = 0; i < 500; i++)
                if (stock.TryTake()) Interlocked.Increment(ref taken);
        });

        Assert.Equal(1000, taken);
        Assert.Equal(0, stock.Available);
    }

    [Fact]
    public void IdGenerator_StartsAtOne()
    {
        var ids = new IdGenerator();

        Assert.Equal(1, ids.Next());
        Assert.Equal(2, ids.Next());
        Assert.Equal(3, ids.Reserve(5));   // 3..7
        Assert.Equal(8, ids.Next());
        Assert.Throws<ArgumentOutOfRangeException>(() => ids.Reserve(0));
    }

    [Fact]
    public void IdGenerator_UniqueAndGapless_UnderRace()
    {
        var ids = new IdGenerator();
        var seen = new ConcurrentBag<long>();

        RunOnThreads(8, _ =>
        {
            for (var i = 0; i < 5000; i++) seen.Add(ids.Next());
        });

        Assert.Equal(Enumerable.Range(1, 40000).Select(i => (long)i), seen.OrderBy(x => x));
    }

    [Fact]
    public void IdGenerator_ReservedRangesDoNotOverlap()
    {
        var ids = new IdGenerator();
        var starts = new ConcurrentBag<long>();

        RunOnThreads(8, _ =>
        {
            for (var i = 0; i < 1000; i++) starts.Add(ids.Reserve(10));
        });

        var ordered = starts.OrderBy(x => x).ToList();
        Assert.Equal(8000, ordered.Count);
        for (var i = 0; i < ordered.Count; i++)
            Assert.Equal(1 + i * 10L, ordered[i]);
    }
}
