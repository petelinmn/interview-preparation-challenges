using Tasks.Task58_RunningMedian;

namespace Tasks.Tests;

public class Task58_RunningMedianTests
{
    private static double Expected(List<double> values)
    {
        var sorted = values.Order().ToList();
        var middle = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
    }

    [Fact]
    public void Empty_Throws()
    {
        var median = new RunningMedian();

        Assert.Equal(0, median.Count);
        Assert.Throws<InvalidOperationException>(() => median.Median);
    }

    [Fact]
    public void SingleValue()
    {
        var median = new RunningMedian();
        median.Add(7);

        Assert.Equal(7, median.Median);
        Assert.Equal(1, median.Count);
    }

    [Fact]
    public void KnownSequence()
    {
        var median = new RunningMedian();
        var expectedMedians = new[] { 5.0, 10.0, 5.0, 4.0, 5.0 };
        var input = new[] { 5.0, 15.0, 1.0, 3.0, 8.0 };

        // [5] -> 5; [5,15] -> 10; [1,5,15] -> 5; [1,3,5,15] -> 4; [1,3,5,8,15] -> 5
        for (var i = 0; i < input.Length; i++)
        {
            median.Add(input[i]);
            Assert.Equal(expectedMedians[i], median.Median);
        }
    }

    [Fact]
    public void Duplicates_AndNegatives()
    {
        var median = new RunningMedian();
        foreach (var x in new[] { -1.0, -1.0, -1.0, 4.0 }) median.Add(x);

        Assert.Equal(-1.0, median.Median);
    }

    [Fact]
    public void AscendingAndDescendingInput()
    {
        var ascending = new RunningMedian();
        var descending = new RunningMedian();
        var ascendingValues = new List<double>();
        var descendingValues = new List<double>();
        for (var i = 1; i <= 101; i++)
        {
            ascending.Add(i);
            ascendingValues.Add(i);
            descending.Add(102 - i);
            descendingValues.Add(102 - i);

            Assert.Equal(Expected(ascendingValues), ascending.Median);
            Assert.Equal(Expected(descendingValues), descending.Median);
        }
    }

    [Fact]
    public void RandomInput_MatchesSorting()
    {
        var random = new Random(21);
        var median = new RunningMedian();
        var values = new List<double>();

        for (var i = 0; i < 2_000; i++)
        {
            var x = random.Next(-50, 50) + random.NextDouble();
            median.Add(x);
            values.Add(x);

            Assert.Equal(Expected(values), median.Median, 10);
            Assert.Equal(values.Count, median.Count);
        }
    }

    [Fact]
    public void NaN_Throws() => Assert.Throws<ArgumentException>(() => new RunningMedian().Add(double.NaN));

    [Fact]
    public void LargeValues_DoNotOverflow()
    {
        var median = new RunningMedian();
        median.Add(double.MaxValue);
        median.Add(double.MaxValue);

        Assert.Equal(double.MaxValue, median.Median);
    }

    [Fact(Timeout = 10_000)]
    public async Task ManyOperations_AreFast() => await Task.Run(() =>
    {
        // Сортировка на каждом Median дала бы ~10^11 операций.
        var random = new Random(1);
        var median = new RunningMedian();
        double sink = 0;

        for (var i = 0; i < 200_000; i++)
        {
            median.Add(random.NextDouble());
            sink += median.Median;
        }

        Assert.InRange(sink / 200_000, 0.4, 0.6);
    });
}
