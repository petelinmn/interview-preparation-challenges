using Tasks.Task148_WindowRange;

namespace Tasks.Tests;

public class Task148_WindowRangeTests
{
    [Fact]
    public void Empty_Throws()
    {
        var w = new WindowRange();
        Assert.Throws<InvalidOperationException>(() => w.Min);
        Assert.Throws<InvalidOperationException>(() => w.Max);
        Assert.Throws<InvalidOperationException>(() => w.RemoveOldest());
    }

    [Fact]
    public void MinMax_TrackWindow()
    {
        var w = new WindowRange();
        foreach (var x in new[] { 5, 1, 9, 3 })
            w.Add(x);

        Assert.Equal(1, w.Min);
        Assert.Equal(9, w.Max);
        Assert.Equal(4, w.Count);

        Assert.Equal(5, w.RemoveOldest());
        Assert.Equal(1, w.Min);
        Assert.Equal(1, w.RemoveOldest());
        Assert.Equal(3, w.Min);
        Assert.Equal(9, w.Max);
        Assert.Equal(9, w.RemoveOldest());
        Assert.Equal(3, w.Max);
    }

    [Fact]
    public void Duplicates_AreCountedSeparately()
    {
        var w = new WindowRange();
        w.Add(5);
        w.Add(5);
        w.Add(2);

        Assert.Equal(5, w.RemoveOldest());
        Assert.Equal(5, w.Max);
        Assert.Equal(5, w.RemoveOldest());
        Assert.Equal(2, w.Max);
        Assert.Equal(1, w.Count);
    }

    [Fact]
    public void RandomOperations_MatchQueueModel()
    {
        var rnd = new Random(9);
        var w = new WindowRange();
        var model = new Queue<int>();
        for (var i = 0; i < 5000; i++)
        {
            if (model.Count > 0 && rnd.Next(3) == 0)
            {
                Assert.Equal(model.Dequeue(), w.RemoveOldest());
            }
            else
            {
                var v = rnd.Next(-20, 20);
                w.Add(v);
                model.Enqueue(v);
            }

            Assert.Equal(model.Count, w.Count);
            if (model.Count > 0)
            {
                Assert.Equal(model.Min(), w.Min);
                Assert.Equal(model.Max(), w.Max);
            }
        }
    }

    [Fact]
    public void LargeWindow_StaysFast()
    {
        var w = new WindowRange();
        for (var i = 0; i < 200_000; i++)
        {
            w.Add(i % 1000);
            if (i >= 1000)
                w.RemoveOldest();
            _ = w.Min;
            _ = w.Max;
        }

        Assert.Equal(1000, w.Count);
    }
}
