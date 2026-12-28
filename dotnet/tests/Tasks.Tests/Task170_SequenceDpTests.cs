using Tasks.Task170_Sequences;

namespace Tasks.Tests;

public class Task170_SequenceDpTests
{
    [Theory]
    [InlineData(new[] { 10, 9, 2, 5, 3, 7, 101, 18 }, 4)]
    [InlineData(new[] { 7, 7, 7 }, 1)]
    [InlineData(new int[0], 0)]
    public void LongestIncreasing(int[] items, int expected) =>
        Assert.Equal(expected, SequenceDp.LongestIncreasing(items));

    [Theory]
    [InlineData("kitten", "sitting", 3)]
    [InlineData("", "abc", 3)]
    [InlineData("same", "same", 0)]
    public void EditDistance(string a, string b, int expected) =>
        Assert.Equal(expected, SequenceDp.EditDistance(a, b));

    [Theory]
    [InlineData(new[] { 2, 7, 9, 3, 1 }, 12)]
    [InlineData(new[] { 5, 1, 1, 5 }, 10)]
    [InlineData(new int[0], 0)]
    public void MaxRob(int[] items, int expected) => Assert.Equal(expected, SequenceDp.MaxRob(items));
}
