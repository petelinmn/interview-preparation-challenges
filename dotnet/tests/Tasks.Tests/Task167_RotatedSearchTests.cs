using Tasks.Task167_RotatedSearch;

namespace Tasks.Tests;

public class Task167_RotatedSearchTests
{
    [Fact]
    public void Все_сдвиги()
    {
        int[] sorted = [10, 20, 30, 40, 50];
        for (var shift = 0; shift < sorted.Length; shift++)
        {
            int[] items = [.. sorted[shift..], .. sorted[..shift]];

            Assert.Equal(10, RotatedSearch.Min(items));
            foreach (var value in sorted)
                Assert.Equal(Array.IndexOf(items, value), RotatedSearch.IndexOf(items, value));
            Assert.Equal(-1, RotatedSearch.IndexOf(items, 35));
        }
    }

    [Fact]
    public void Пустой_массив()
    {
        Assert.Throws<ArgumentException>(() => RotatedSearch.Min([]));
        Assert.Equal(-1, RotatedSearch.IndexOf([], 1));
    }
}
