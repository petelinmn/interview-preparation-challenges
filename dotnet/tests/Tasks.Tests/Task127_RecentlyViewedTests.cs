using Tasks.InterviewTasks.Task127_RecentlyViewed;

namespace Tasks.Tests;

public class Task127_RecentlyViewedTests
{
    private const int TimeoutMs = 10_000;

    [Fact]
    public void Constructor_ValidatesCapacity()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RecentlyViewed(0));
        _ = new RecentlyViewed(1);
    }

    [Fact]
    public void ValidatesArguments()
    {
        var recent = new RecentlyViewed();
        Assert.ThrowsAny<ArgumentException>(() => recent.Add(1, ""));
        Assert.ThrowsAny<ArgumentException>(() => recent.Add(1, null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => recent.Get(1, 0));
    }

    [Fact]
    public void UnknownUser_Empty()
    {
        Assert.Empty(new RecentlyViewed().Get(42, 5));
    }

    [Fact]
    public void NewestFirst()
    {
        var recent = new RecentlyViewed();
        recent.Add(1, "a");
        recent.Add(1, "b");
        recent.Add(1, "c");

        Assert.Equal(["c", "b", "a"], recent.Get(1, 10));
    }

    [Fact]
    public void RepeatedView_MovesToFront_NoDuplicate()
    {
        var recent = new RecentlyViewed();
        recent.Add(1, "a");
        recent.Add(1, "b");
        recent.Add(1, "c");
        recent.Add(1, "a");

        Assert.Equal(["a", "c", "b"], recent.Get(1, 10));
    }

    [Fact]
    public void RepeatedViewOfNewest_StaysSingle()
    {
        var recent = new RecentlyViewed();
        recent.Add(1, "a");
        recent.Add(1, "a");
        Assert.Equal(["a"], recent.Get(1, 10));
    }

    [Fact]
    public void Capacity_DropsOldest()
    {
        var recent = new RecentlyViewed(capacity: 3);
        foreach (var p in new[] { "a", "b", "c", "d", "e" })
            recent.Add(1, p);

        Assert.Equal(["e", "d", "c"], recent.Get(1, 10));
    }

    [Fact]
    public void RepeatAtCapacity_DoesNotDropAnything()
    {
        var recent = new RecentlyViewed(capacity: 3);
        recent.Add(1, "a");
        recent.Add(1, "b");
        recent.Add(1, "c");
        recent.Add(1, "a");

        Assert.Equal(["a", "c", "b"], recent.Get(1, 10));
    }

    [Fact]
    public void Get_RespectsCount()
    {
        var recent = new RecentlyViewed();
        recent.Add(1, "a");
        recent.Add(1, "b");
        recent.Add(1, "c");

        Assert.Equal(["c", "b"], recent.Get(1, 2));
    }

    [Fact]
    public void Users_AreIndependent()
    {
        var recent = new RecentlyViewed();
        recent.Add(1, "a");
        recent.Add(2, "b");

        Assert.Equal(["a"], recent.Get(1, 10));
        Assert.Equal(["b"], recent.Get(2, 10));
    }

    [Fact]
    public void Get_ReturnsSnapshot()
    {
        var recent = new RecentlyViewed();
        recent.Add(1, "a");
        var snapshot = recent.Get(1, 10);

        recent.Add(1, "b");
        recent.Remove(1, "a");

        Assert.Equal(["a"], snapshot);
    }

    [Fact]
    public void Remove_RemovesProduct_UnknownIsNoop()
    {
        var recent = new RecentlyViewed();
        recent.Add(1, "a");
        recent.Add(1, "b");

        recent.Remove(1, "a");
        recent.Remove(1, "zzz");
        recent.Remove(99, "a");

        Assert.Equal(["b"], recent.Get(1, 10));
    }

    [Fact]
    public void EmptyUsers_AreNotTracked()
    {
        var recent = new RecentlyViewed();
        recent.Add(1, "a");
        recent.Add(2, "b");
        Assert.Equal(2, recent.TrackedUsers);

        recent.Remove(1, "a");
        Assert.Equal(1, recent.TrackedUsers);
        Assert.Empty(recent.Get(1, 10));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ConcurrentAccess_IsSafe_AndInvariantsHold()
    {
        var recent = new RecentlyViewed(capacity: 5);

        await Task.WhenAll(Enumerable.Range(0, 8).Select(t => Task.Run(() =>
        {
            var random = new Random(t);
            for (var i = 0; i < 5000; i++)
            {
                var user = random.Next(3);
                var product = "p" + random.Next(10);
                switch (random.Next(3))
                {
                    case 0:
                        recent.Add(user, product);
                        break;
                    case 1:
                        recent.Remove(user, product);
                        break;
                    default:
                        var list = recent.Get(user, 10);
                        Assert.True(list.Count <= 5);
                        Assert.Equal(list.Count, list.Distinct().Count());
                        break;
                }
            }
        })));

        for (var user = 0; user < 3; user++)
        {
            var list = recent.Get(user, 10);
            Assert.True(list.Count <= 5);
            Assert.Equal(list.Count, list.Distinct().Count());
        }
    }
}
