using Tasks.Task31_Linq;

namespace Tasks.Tests;

public class Task31_LinqWarmupTests
{
    [Fact]
    public void EvenSquares() =>
        Assert.Equal([4, 16, 36, 0], LinqWarmup.EvenSquares([1, 2, 3, 4, 5, 6, 0, -3]));

    [Fact]
    public void EvenSquares_NegativeEven_IsSquared() =>
        Assert.Equal([16], LinqWarmup.EvenSquares([-4]));

    [Fact]
    public void LongestWord_FirstOfEquals() =>
        Assert.Equal("bb", LinqWarmup.LongestWord(["a", "bb", "cc", "d"]));

    [Fact]
    public void LongestWord_Empty_IsNull() => Assert.Null(LinqWarmup.LongestWord([]));

    [Fact]
    public void GroupByLength_KeepsOrder()
    {
        var groups = LinqWarmup.GroupByLength(["to", "be", "or", "not", "to", "be"]);

        Assert.Equal(2, groups.Count);
        Assert.Equal(["to", "be", "or", "to", "be"], groups[2]);
        Assert.Equal(["not"], groups[3]);
    }

    [Fact]
    public void AverageOfPositive()
    {
        Assert.Equal(3.0, LinqWarmup.AverageOfPositive([1, 5, -10, 0]));
        Assert.Null(LinqWarmup.AverageOfPositive([-1, 0]));
        Assert.Null(LinqWarmup.AverageOfPositive([]));
    }

    [Fact]
    public void DistinctSortedIgnoreCase_KeepsFirstSpelling()
    {
        var result = LinqWarmup.DistinctSortedIgnoreCase(["banana", "Apple", "apple", "cherry", "BANANA"]);

        Assert.Equal(["Apple", "banana", "cherry"], result);
    }
}
