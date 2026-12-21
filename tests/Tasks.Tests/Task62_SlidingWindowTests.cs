using Tasks.Task62_SlidingWindow;

namespace Tasks.Tests;

public class Task62_SlidingWindowTests
{
    private static int[] Naive(int[] numbers, int k) =>
        Enumerable.Range(0, numbers.Length - k + 1).Select(i => numbers[i..(i + k)].Max()).ToArray();

    [Fact]
    public void ClassicExample() =>
        Assert.Equal([3, 3, 5, 5, 6, 7], SlidingWindow.Max([1, 3, -1, -3, 5, 3, 6, 7], 3));

    [Fact]
    public void WindowOfOne_IsTheSameArray() =>
        Assert.Equal([4, -2, 7], SlidingWindow.Max([4, -2, 7], 1));

    [Fact]
    public void WindowAsWideAsArray_IsSingleMaximum() =>
        Assert.Equal([9], SlidingWindow.Max([3, 9, 2], 3));

    [Fact]
    public void MonotonicInputs()
    {
        Assert.Equal([3, 4, 5], SlidingWindow.Max([1, 2, 3, 4, 5], 3));
        Assert.Equal([5, 4, 3], SlidingWindow.Max([5, 4, 3, 2, 1], 3));
    }

    [Fact]
    public void EqualValues()
    {
        Assert.Equal([2, 2, 2], SlidingWindow.Max([2, 2, 2, 2], 2));
        Assert.Equal([1], SlidingWindow.Max([1], 1));
    }

    [Fact]
    public void ExtremeValues() =>
        Assert.Equal([int.MaxValue, int.MaxValue, 0], SlidingWindow.Max([int.MinValue, int.MaxValue, int.MinValue, 0], 2));

    [Fact]
    public void MaximumLeavesTheWindow() =>
        // 10 выходит из окна после первого шага; окна: [10,1,3] [1,3,2] [3,2,3] [2,3,4]
        Assert.Equal([10, 3, 3, 4], SlidingWindow.Max([10, 1, 3, 2, 3, 4], 3));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(4)]
    public void InvalidWindow_Throws(int k) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => SlidingWindow.Max([1, 2, 3], k));

    [Fact]
    public void EmptyArray_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => SlidingWindow.Max([], 1));

    [Fact]
    public void Null_Throws() => Assert.Throws<ArgumentNullException>(() => SlidingWindow.Max(null!, 1));

    [Fact]
    public void RandomInput_MatchesNaive()
    {
        var random = new Random(13);
        for (var round = 0; round < 200; round++)
        {
            var numbers = Enumerable.Range(0, random.Next(1, 60)).Select(_ => random.Next(-20, 20)).ToArray();
            var k = random.Next(1, numbers.Length + 1);

            Assert.Equal(Naive(numbers, k), SlidingWindow.Max(numbers, k));
        }
    }

    [Fact(Timeout = 10_000)]
    public async Task LargeInput_IsLinear() => await Task.Run(() =>
    {
        // O(n * k) здесь — это 1.5 * 10^10 операций.
        var random = new Random(8);
        var numbers = Enumerable.Range(0, 300_000).Select(_ => random.Next()).ToArray();

        var result = SlidingWindow.Max(numbers, 50_000);

        Assert.Equal(250_001, result.Length);
        Assert.Equal(numbers[..50_000].Max(), result[0]);
        Assert.Equal(numbers[^50_000..].Max(), result[^1]);
    });
}
