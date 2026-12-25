using Tasks.Task144_RateTable;

namespace Tasks.Tests;

public class Task144_RateTableTests
{
    private static RateTable Sample() => new([(50_000m, 0.3m), (0m, 0.1m), (10_000m, 0.2m)]);

    [Theory]
    [InlineData(0, 0.1)]
    [InlineData(9_999.99, 0.1)]
    [InlineData(10_000, 0.2)]
    [InlineData(49_999, 0.2)]
    [InlineData(50_000, 0.3)]
    [InlineData(1_000_000, 0.3)]
    public void RateFor_UsesFloorStep(double amount, double rate) =>
        Assert.Equal((decimal)rate, Sample().RateFor((decimal)amount));

    [Fact]
    public void RateFor_BelowFirstStep_Throws()
    {
        var t = new RateTable([(100m, 0.1m)]);
        Assert.Throws<ArgumentOutOfRangeException>(() => t.RateFor(99m));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(5_000, 500)]
    [InlineData(10_000, 1_000)]
    [InlineData(30_000, 5_000)]
    [InlineData(60_000, 12_000)]
    public void ProgressiveTax_SumsSteps(double amount, double tax) =>
        Assert.Equal((decimal)tax, Sample().ProgressiveTax((decimal)amount));

    [Fact]
    public void ProgressiveTax_BelowFirstStep_Throws()
    {
        var t = new RateTable([(100m, 0.1m)]);
        Assert.Throws<ArgumentOutOfRangeException>(() => t.ProgressiveTax(50m));
    }

    [Fact]
    public void Constructor_Validates()
    {
        Assert.Throws<ArgumentException>(() => new RateTable([]));
        Assert.Throws<ArgumentException>(() => new RateTable([(0m, 0.1m), (0m, 0.2m)]));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RateTable([(0m, 1.5m)]));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RateTable([(0m, -0.1m)]));
    }

    [Fact]
    public void ManySteps_AgreeWithLinearScan()
    {
        var rnd = new Random(3);
        var steps = Enumerable.Range(0, 500).Select(i => ((decimal)(i * 100), (decimal)rnd.Next(0, 101) / 100)).ToList();
        var table = new RateTable(steps.OrderBy(_ => rnd.Next()));

        for (var x = 0; x < 50_000; x += 37)
        {
            var expected = steps.Last(s => s.Item1 <= x).Item2;
            Assert.Equal(expected, table.RateFor(x));
        }
    }
}
