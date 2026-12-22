using Tasks.Task36_Extensions;

namespace Tasks.Tests;

public class Task36_ExtensionsTests
{
    [Theory]
    [InlineData("Hello, world", 8, "Hello...")]
    [InlineData("Hello", 5, "Hello")]
    [InlineData("Hi", 10, "Hi")]
    [InlineData("", 3, "")]
    [InlineData("abcdef", 3, "...")]
    public void Truncate(string text, int max, string expected) =>
        Assert.Equal(expected, text.Truncate(max));

    [Fact]
    public void Truncate_CustomSuffix() => Assert.Equal("abcd~", "abcdefgh".Truncate(5, "~"));

    [Fact]
    public void Truncate_TooSmallLimit_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => "abcdef".Truncate(2));

    [Theory]
    [InlineData("Hello,  World!", "hello-world")]
    [InlineData("  --Already--Slug--  ", "already-slug")]
    [InlineData("C# 14 & .NET 10", "c-14-net-10")]
    [InlineData("Привет, мир", "привет-мир")]
    [InlineData("!!!", "")]
    [InlineData("", "")]
    public void ToSlug(string text, string expected) => Assert.Equal(expected, text.ToSlug());

    [Fact]
    public void ContainsIgnoreCase()
    {
        Assert.True("Hello World".ContainsIgnoreCase("WORLD"));
        Assert.False("Hello World".ContainsIgnoreCase("earth"));
        Assert.True("abc".ContainsIgnoreCase(""));
    }

    [Fact]
    public void NullText_Throws()
    {
        string? text = null;

        Assert.Throws<ArgumentNullException>(() => text!.Truncate(5));
        Assert.Throws<ArgumentNullException>(() => text!.ToSlug());
        Assert.Throws<ArgumentNullException>(() => text!.ContainsIgnoreCase("a"));
    }

    [Fact]
    public void Batches_SplitsIntoChunks()
    {
        var batches = Enumerable.Range(1, 7).Batches(3).ToList();

        Assert.Equal(3, batches.Count);
        Assert.Equal([1, 2, 3], batches[0]);
        Assert.Equal([4, 5, 6], batches[1]);
        Assert.Equal([7], batches[2]);
    }

    [Fact]
    public void Batches_EmptySource_NoBatches() => Assert.Empty(new int[0].Batches(2));

    [Fact]
    public void Batches_IsLazy_AndWorksOnInfiniteSource()
    {
        var pulled = 0;
        IEnumerable<int> Infinite()
        {
            while (true) { pulled++; yield return pulled; }
        }

        var batches = Infinite().Batches(2);
        Assert.Equal(0, pulled);

        var firstTwo = batches.Take(2).ToList();

        Assert.Equal([1, 2], firstTwo[0]);
        Assert.Equal([3, 4], firstTwo[1]);
    }

    [Fact]
    public void Batches_InvalidSize_ThrowsImmediately() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => { Enumerable.Range(0, 3).Batches(0); });
}
