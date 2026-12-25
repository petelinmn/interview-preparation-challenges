using Tasks.Task150_TimerQueue;

namespace Tasks.Tests;

public class Task150_TimerQueueTests
{
    [Fact]
    public void PopDue_ReturnsInTimeOrder_AndRemoves()
    {
        var q = new TimerQueue();
        q.Schedule("c", 30);
        q.Schedule("a", 10);
        q.Schedule("b", 20);

        Assert.Equal(["a", "b"], q.PopDue(25));
        Assert.Equal(1, q.Count);
        Assert.Equal(30L, q.NextAt);
        Assert.Empty(q.PopDue(25));
        Assert.Equal(["c"], q.PopDue(30));
        Assert.Null(q.NextAt);
    }

    [Fact]
    public void SameTime_KeepsSchedulingOrder()
    {
        var q = new TimerQueue();
        q.Schedule("z", 5);
        q.Schedule("a", 5);
        q.Schedule("m", 5);

        Assert.Equal(["z", "a", "m"], q.PopDue(5));
    }

    [Fact]
    public void Reschedule_MovesTimer()
    {
        var q = new TimerQueue();
        q.Schedule("a", 10);
        q.Schedule("b", 20);
        q.Schedule("a", 30);

        Assert.Equal(2, q.Count);
        Assert.Equal(["b"], q.PopDue(25));
        Assert.Equal(["a"], q.PopDue(30));
    }

    [Fact]
    public void Reschedule_ToSameTime_GoesToBackOfTies()
    {
        var q = new TimerQueue();
        q.Schedule("a", 5);
        q.Schedule("b", 5);
        q.Schedule("a", 5);

        Assert.Equal(["b", "a"], q.PopDue(5));
    }

    [Fact]
    public void Cancel()
    {
        var q = new TimerQueue();
        q.Schedule("a", 10);
        q.Schedule("b", 20);

        Assert.True(q.Cancel("a"));
        Assert.False(q.Cancel("a"));
        Assert.False(q.Cancel("nope"));
        Assert.Equal(20L, q.NextAt);
        Assert.Equal(["b"], q.PopDue(100));
    }

    [Fact]
    public void Past_Timers_FireImmediately()
    {
        var q = new TimerQueue();
        q.Schedule("old", -50);
        Assert.Equal(["old"], q.PopDue(0));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Schedule_RequiresId(string? id) =>
        Assert.Throws<ArgumentException>(() => new TimerQueue().Schedule(id!, 1));

    [Fact]
    public void RandomOperations_MatchModel()
    {
        var rnd = new Random(21);
        var q = new TimerQueue();
        var model = new List<(long At, int Seq, string Id)>();
        var seq = 0;
        for (var i = 0; i < 3000; i++)
        {
            var id = "t" + rnd.Next(25);
            switch (rnd.Next(4))
            {
                case 0:
                    Assert.Equal(model.RemoveAll(m => m.Id == id) > 0, q.Cancel(id));
                    break;
                case 1:
                    var now = rnd.Next(0, 100);
                    var expected = model.Where(m => m.At <= now).OrderBy(m => m.At).ThenBy(m => m.Seq)
                        .Select(m => m.Id).ToList();
                    model.RemoveAll(m => m.At <= now);
                    Assert.Equal(expected, q.PopDue(now));
                    break;
                default:
                    var at = rnd.Next(0, 100);
                    model.RemoveAll(m => m.Id == id);
                    model.Add((at, seq++, id));
                    q.Schedule(id, at);
                    break;
            }

            Assert.Equal(model.Count, q.Count);
            Assert.Equal(model.Count == 0 ? null : model.Min(m => m.At), q.NextAt);
        }
    }
}
