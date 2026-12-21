using Tasks.Task85_Sorting;

namespace Tasks.Tests;

public class Task85_SortingWarmupTests
{
    [Fact]
    public void ByLastThenFirst_SortsByAllThreeKeys()
    {
        var people = new List<Person>
        {
            new("bob", "Smith", 30),
            new("Alice", "smith", 25),
            new("alice", "Smith", 40),
            new("Zed", "Adams", 50),
        };

        var sorted = SortingWarmup.ByLastThenFirst(people);

        Assert.Equal(
            ["Zed Adams 50", "alice Smith 40", "Alice smith 25", "bob Smith 30"],
            sorted.Select(p => $"{p.First} {p.Last} {p.Age}"));
    }

    [Fact]
    public void ByLastThenFirst_DoesNotChangeSource_AndKeepsEqualOnesInOrder()
    {
        var first = new Person("a", "b", 1);
        var second = first with { };
        var people = new List<Person> { new("z", "z", 1), first, second };

        var sorted = SortingWarmup.ByLastThenFirst(people);

        Assert.Equal("z", people[0].First);
        Assert.Same(first, sorted[0]);
        Assert.Same(second, sorted[1]);
    }

    private sealed record Item(int Key, int Id);

    [Fact]
    public void StableSort_KeepsOrderOfEqualElements()
    {
        var list = Enumerable.Range(0, 300).Select(i => new Item(i * 7 % 5, i)).ToList();

        SortingWarmup.StableSort(list, (a, b) => a.Key.CompareTo(b.Key));

        Assert.Equal(300, list.Count);
        for (var i = 1; i < list.Count; i++)
        {
            Assert.True(list[i - 1].Key <= list[i].Key);
            if (list[i - 1].Key == list[i].Key)
                Assert.True(list[i - 1].Id < list[i].Id, $"порядок нарушен на позиции {i}");
        }
    }

    [Fact]
    public void StableSort_SortsInPlace_SameListInstance()
    {
        var list = new List<int> { 3, 1, 2 };

        SortingWarmup.StableSort(list, (a, b) => a.CompareTo(b));

        Assert.Equal([1, 2, 3], list);
    }

    [Fact]
    public void LengthThenAlpha_OrdersAsSpecified()
    {
        List<string?> words = ["ccc", null, "b", "aa", "a", "bb", null, "AA"];

        words.Sort(new LengthThenAlphaComparer());

        Assert.Equal([null, null, "a", "b", "AA", "aa", "bb", "ccc"], words);
    }

    [Fact]
    public void LengthThenAlpha_SymmetricAndZeroForEqual()
    {
        var comparer = new LengthThenAlphaComparer();

        Assert.Equal(0, comparer.Compare(null, null));
        Assert.Equal(0, comparer.Compare("x", "x"));
        Assert.True(comparer.Compare(null, "") < 0);
        Assert.True(comparer.Compare("", null) > 0);
        Assert.True(comparer.Compare("a", "bb") < 0);
        Assert.True(comparer.Compare("bb", "a") > 0);
    }
}
