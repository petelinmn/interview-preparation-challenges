using Tasks.Task35_Tuples;

namespace Tasks.Tests;

public class Task35_TupleWarmupTests
{
    [Fact]
    public void MinMax()
    {
        var (min, max) = TupleWarmup.MinMax([3, -2, 9, 4]);

        Assert.Equal(-2, min);
        Assert.Equal(9, max);
        Assert.Equal((5, 5), TupleWarmup.MinMax([5]));
    }

    [Fact]
    public void MinMax_Empty_Throws() =>
        Assert.Throws<InvalidOperationException>(() => TupleWarmup.MinMax([]));

    [Fact]
    public void DivRem()
    {
        var (quotient, remainder) = TupleWarmup.DivRem(17, 5);

        Assert.Equal(3, quotient);
        Assert.Equal(2, remainder);
        Assert.Equal((-3, -2), TupleWarmup.DivRem(-17, 5));
        Assert.Throws<DivideByZeroException>(() => TupleWarmup.DivRem(1, 0));
    }

    [Theory]
    [InlineData("Ada Lovelace", "Ada", "Lovelace")]
    [InlineData("Ada Augusta King", "Ada", "King")]
    [InlineData("  Ada   Lovelace  ", "Ada", "Lovelace")]
    [InlineData("Madonna", "Madonna", "")]
    [InlineData("", "", "")]
    [InlineData("   ", "", "")]
    public void SplitName(string full, string first, string last) =>
        Assert.Equal((first, last), TupleWarmup.SplitName(full));

    [Fact]
    public void Stats()
    {
        Assert.Equal((4, 2.5), TupleWarmup.Stats([1, 2, 3, 4]));
        Assert.Equal((0, 0.0), TupleWarmup.Stats([]));
    }

    [Fact]
    public void Swap_WorksForAnyType()
    {
        var (a, b) = (1, 2);
        TupleWarmup.Swap(ref a, ref b);
        Assert.Equal((2, 1), (a, b));

        var (s, t) = ("x", "y");
        TupleWarmup.Swap(ref s, ref t);
        Assert.Equal(("y", "x"), (s, t));
    }
}
