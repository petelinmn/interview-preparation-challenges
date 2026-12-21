using Tasks.Task42_Collections;

namespace Tasks.Tests;

public class Task42_CollectionsWarmupTests
{
    [Fact]
    public void TopWords_CountsCaseInsensitively_AndSortsByCountThenAlphabet()
    {
        var top = CollectionsWarmup.TopWords("The cat and the dog. THE end, and... cat!", 3);

        Assert.Equal([("the", 3), ("and", 2), ("cat", 2)], top);
    }

    [Fact]
    public void TopWords_TiesAreAlphabetical()
    {
        var top = CollectionsWarmup.TopWords("pear apple fig", 2);

        Assert.Equal([("apple", 1), ("fig", 1)], top);
    }

    [Fact]
    public void TopWords_EdgeCases()
    {
        Assert.Empty(CollectionsWarmup.TopWords("", 5));
        Assert.Empty(CollectionsWarmup.TopWords("a b c", 0));
        Assert.Empty(CollectionsWarmup.TopWords("123 !!! ---", 5));
        Assert.Equal(3, CollectionsWarmup.TopWords("a b c", 10).Count);
        Assert.Throws<ArgumentOutOfRangeException>(() => CollectionsWarmup.TopWords("a", -1));
    }

    [Fact]
    public void TopWords_SplitsOnNonLetters() =>
        Assert.Equal([("it", 2), ("s", 2)], CollectionsWarmup.TopWords("it's it's", 5));

    [Fact]
    public void HasDuplicates()
    {
        Assert.True(CollectionsWarmup.HasDuplicates([1, 2, 3, 1]));
        Assert.False(CollectionsWarmup.HasDuplicates([1, 2, 3]));
        Assert.False(CollectionsWarmup.HasDuplicates(new List<string>()));
        Assert.True(CollectionsWarmup.HasDuplicates(["a", "b", "a"]));
    }

    [Fact]
    public void HasDuplicates_StopsAtFirstDuplicate()
    {
        var pulled = 0;
        IEnumerable<int> Source()
        {
            foreach (var x in new[] { 1, 2, 1, 3, 4, 5 })
            {
                pulled++;
                yield return x;
            }
        }

        Assert.True(CollectionsWarmup.HasDuplicates(Source()));
        Assert.Equal(3, pulled);
    }

    [Fact]
    public void CommonElements()
    {
        Assert.Equal([2, 3], CollectionsWarmup.CommonElements([3, 1, 2, 2, 3], [2, 3, 3, 4]));
        Assert.Empty(CollectionsWarmup.CommonElements([1, 2], [3, 4]));
        Assert.Empty(CollectionsWarmup.CommonElements([], [1]));
    }

    [Fact]
    public void LastN()
    {
        Assert.Equal([4, 5, 6], CollectionsWarmup.LastN(Enumerable.Range(1, 6), 3));
        Assert.Equal([1, 2], CollectionsWarmup.LastN([1, 2], 5));
        Assert.Empty(CollectionsWarmup.LastN([1, 2], 0));
        Assert.Empty(CollectionsWarmup.LastN(new List<int>(), 3));
        Assert.Throws<ArgumentOutOfRangeException>(() => CollectionsWarmup.LastN([1], -1));
    }

    [Fact]
    public void LastN_WorksOnLargeStream()
    {
        var last = CollectionsWarmup.LastN(Enumerable.Range(0, 1_000_000), 2);

        Assert.Equal([999_998, 999_999], last);
    }
}
