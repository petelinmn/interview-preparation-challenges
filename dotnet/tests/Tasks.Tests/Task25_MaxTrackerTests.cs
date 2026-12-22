using Tasks.Task25_MaxTracker;

namespace Tasks.Tests;

public class Task25_MaxTrackerTests
{
    [Fact]
    public void Empty_IsMinValue() => Assert.Equal(long.MinValue, new MaxTracker().Max);

    [Fact]
    public void Report_KeepsLargest()
    {
        var tracker = new MaxTracker();

        Assert.True(tracker.Report(-5));
        Assert.True(tracker.Report(10));
        Assert.False(tracker.Report(10));
        Assert.False(tracker.Report(3));
        Assert.Equal(10, tracker.Max);
    }

    [Fact]
    public void ConcurrentReports_MaxIsNotLost()
    {
        for (var round = 0; round < 50; round++)
        {
            var tracker = new MaxTracker();

            Parallel.For(0, 10_000, i => tracker.Report(i));

            Assert.Equal(9_999, tracker.Max);
        }
    }

    [Fact]
    public void ConcurrentSameValue_OnlyOneWins()
    {
        for (var round = 0; round < 200; round++)
        {
            var tracker = new MaxTracker();
            var wins = 0;

            Parallel.For(0, 100, _ =>
            {
                if (tracker.Report(1)) Interlocked.Increment(ref wins);
            });

            Assert.Equal(1, wins);
        }
    }
}
