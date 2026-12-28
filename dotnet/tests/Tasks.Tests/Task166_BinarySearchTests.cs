using Tasks.Task166_BinarySearch;

namespace Tasks.Tests;

public class Task166_BinarySearchTests
{
    private static readonly int[] Items = [1, 3, 3, 3, 7, int.MaxValue];

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(3, 1, 4)]
    [InlineData(5, 4, 4)]
    [InlineData(int.MaxValue, 5, 6)]
    public void Границы(int value, int lower, int upper)
    {
        Assert.Equal(lower, BinarySearch.LowerBound(Items, value));
        Assert.Equal(upper, BinarySearch.UpperBound(Items, value));
        Assert.Equal(upper - lower, BinarySearch.Count(Items, value));
    }

    [Fact]
    public void Пустой_массив() => Assert.Equal(0, BinarySearch.LowerBound([], 1));
}
