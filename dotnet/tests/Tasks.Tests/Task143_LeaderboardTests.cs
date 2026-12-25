using Tasks.Task143_Leaderboard;

namespace Tasks.Tests;

public class Task143_LeaderboardTests
{
    private static Leaderboard Sample()
    {
        var b = new Leaderboard();
        b.Update("bob", 50);
        b.Update("alice", 70);
        b.Update("carol", 50);
        b.Update("dave", 10);
        return b;
    }

    [Fact]
    public void Top_OrdersByScoreDescThenName()
    {
        Assert.Equal(
            [("alice", 70), ("bob", 50), ("carol", 50)],
            Sample().Top(3));
    }

    [Fact]
    public void Top_Boundaries()
    {
        var b = Sample();
        Assert.Empty(b.Top(0));
        Assert.Empty(b.Top(-1));
        Assert.Equal(4, b.Top(100).Count);
        Assert.Empty(new Leaderboard().Top(5));
    }

    [Fact]
    public void Update_ReplacesScore_NotAdds()
    {
        var b = Sample();
        b.Update("dave", 100);

        Assert.Equal(4, b.Count);
        Assert.Equal(("dave", 100), b.Top(1)[0]);
        Assert.Equal(2, b.Rank("alice"));
    }

    [Fact]
    public void Update_SameScoreTwice_NoDuplicate()
    {
        var b = Sample();
        b.Update("bob", 50);
        Assert.Equal(4, b.Count);
        Assert.Equal(4, b.Top(10).Count);
    }

    [Fact]
    public void Rank_IsOneBased_AndUniqueForTies()
    {
        var b = Sample();
        Assert.Equal(1, b.Rank("alice"));
        Assert.Equal(2, b.Rank("bob"));
        Assert.Equal(3, b.Rank("carol"));
        Assert.Equal(4, b.Rank("dave"));
        Assert.Null(b.Rank("nobody"));
    }

    [Fact]
    public void Remove_RemovesFromOrder()
    {
        var b = Sample();
        Assert.True(b.Remove("alice"));
        Assert.False(b.Remove("alice"));
        Assert.False(b.Remove("nobody"));
        Assert.Equal(3, b.Count);
        Assert.Equal("bob", b.Top(1)[0].Player);
        Assert.Equal(1, b.Rank("bob"));
    }

    [Fact]
    public void NamesAreCaseSensitive_AndOrdinal()
    {
        var b = new Leaderboard();
        b.Update("a", 1);
        b.Update("A", 1);
        Assert.Equal(2, b.Count);
        Assert.Equal("A", b.Top(1)[0].Player);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Update_RequiresName(string? name) =>
        Assert.Throws<ArgumentException>(() => new Leaderboard().Update(name!, 1));

    [Fact]
    public void RandomOperations_MatchSortedModel()
    {
        var rnd = new Random(7);
        var b = new Leaderboard();
        var model = new Dictionary<string, int>();
        for (var i = 0; i < 2000; i++)
        {
            var name = "p" + rnd.Next(30);
            if (rnd.Next(4) == 0)
            {
                Assert.Equal(model.Remove(name), b.Remove(name));
            }
            else
            {
                var s = rnd.Next(10);
                b.Update(name, s);
                model[name] = s;
            }
        }

        var expected = model.OrderByDescending(p => p.Value).ThenBy(p => p.Key, StringComparer.Ordinal)
            .Select(p => (p.Key, p.Value)).ToList();
        Assert.Equal(expected, b.Top(1000));
        for (var i = 0; i < expected.Count; i++)
            Assert.Equal(i + 1, b.Rank(expected[i].Key));
    }
}
