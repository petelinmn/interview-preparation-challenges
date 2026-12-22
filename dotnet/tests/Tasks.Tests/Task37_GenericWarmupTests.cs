using Tasks.Task37_Generics;

namespace Tasks.Tests;

public class Task37_GenericWarmupTests
{
    [Fact]
    public void MaxOf_WorksForDifferentTypes()
    {
        Assert.Equal(9, GenericWarmup.MaxOf([3, 9, 2]));
        Assert.Equal("pear", GenericWarmup.MaxOf(["apple", "pear", "fig"]));
        Assert.Equal(new DateTime(2026, 5, 1), GenericWarmup.MaxOf([new DateTime(2026, 1, 1), new DateTime(2026, 5, 1)]));
        Assert.Equal(-1.5, GenericWarmup.MaxOf([-3.0, -1.5]));
    }

    [Fact]
    public void MaxOf_Empty_Throws() =>
        Assert.Throws<InvalidOperationException>(() => GenericWarmup.MaxOf(new List<int>()));

    [Fact]
    public void IndexOfFirst()
    {
        Assert.Equal(2, GenericWarmup.IndexOfFirst([1, 3, 4, 6], x => x % 2 == 0));
        Assert.Equal(-1, GenericWarmup.IndexOfFirst(["a", "b"], s => s == "z"));
        Assert.Equal(-1, GenericWarmup.IndexOfFirst(new List<int>(), _ => true));
    }

    [Fact]
    public void IndexOfFirst_StopsAtFirstMatch()
    {
        var calls = 0;

        GenericWarmup.IndexOfFirst([1, 2, 3, 4], x => { calls++; return x == 2; });

        Assert.Equal(2, calls);
    }

    [Fact]
    public void CountBy()
    {
        var counts = GenericWarmup.CountBy(["apple", "avocado", "banana", "blueberry", "cherry"], s => s[0]);

        Assert.Equal(3, counts.Count);
        Assert.Equal(2, counts['a']);
        Assert.Equal(2, counts['b']);
        Assert.Equal(1, counts['c']);
    }

    [Fact]
    public void Pair_Swapped()
    {
        var pair = new Pair<int, string>(1, "one");

        var swapped = pair.Swapped();

        Assert.Equal("one", swapped.First);
        Assert.Equal(1, swapped.Second);
        Assert.Equal(pair, swapped.Swapped());
    }
}
