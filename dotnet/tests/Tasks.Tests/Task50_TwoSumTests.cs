using Tasks.Task50_TwoSum;

namespace Tasks.Tests;

public class Task50_TwoSumTests
{
    [Fact]
    public void FindsPair()
    {
        Assert.Equal((0, 1), TwoSum.Find([2, 7, 11, 15], 9));
        Assert.Equal((1, 2), TwoSum.Find([3, 2, 4], 6));
        Assert.Equal((0, 3), TwoSum.Find([1, 5, 9, 4], 5));
    }

    [Fact]
    public void NoPair_ReturnsNull()
    {
        Assert.Null(TwoSum.Find([1, 2, 3], 100));
        Assert.Null(TwoSum.Find([], 0));
    }

    [Fact]
    public void SameElementCannotBeUsedTwice()
    {
        Assert.Null(TwoSum.Find([3], 6));
        Assert.Null(TwoSum.Find([3, 1, 4], 6));
    }

    [Fact]
    public void Duplicates()
    {
        Assert.Equal((0, 1), TwoSum.Find([3, 3], 6));
        Assert.Equal((0, 2), TwoSum.Find([0, 4, 0], 0));
    }

    [Fact]
    public void NegativeNumbers()
    {
        Assert.Equal((0, 3), TwoSum.Find([-3, 4, 3, 90], 87));
        Assert.Equal((0, 1), TwoSum.Find([-5, 5], 0));
    }

    [Fact]
    public void ReturnsSmallestSecondIndex() =>
        Assert.Equal((0, 2), TwoSum.Find([1, 4, 3, 2, 5], 4));

    [Fact]
    public void NoIntOverflow()
    {
        Assert.Equal((0, 1), TwoSum.Find([int.MinValue, int.MaxValue], -1));
        Assert.Null(TwoSum.Find([int.MaxValue, int.MaxValue], int.MinValue));
        // при сложении в int MaxValue + 1 "превращается" в MinValue — ложная пара
        Assert.Null(TwoSum.Find([int.MaxValue, 1], int.MinValue));
    }

    [Fact]
    public void Null_Throws() => Assert.Throws<ArgumentNullException>(() => TwoSum.Find(null!, 1));

    [Fact(Timeout = 10_000)]
    public async Task WorksInLinearTime() => await Task.Run(() =>
    {
        const int n = 1_000_000;
        var numbers = Enumerable.Range(0, n).Select(i => i * 2).ToArray();

        var pair = TwoSum.Find(numbers, 2 * (n - 2) + 2 * (n - 1));

        Assert.Equal((n - 2, n - 1), pair);
    });
}
