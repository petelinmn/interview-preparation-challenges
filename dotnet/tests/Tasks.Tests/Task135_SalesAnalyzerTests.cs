using Tasks.InterviewTasks.Task135_SalesReport;

namespace Tasks.Tests;

public class Task135_SalesAnalyzerTests
{
    private static Sale S(string product, string region, string date, int qty, decimal price) =>
        new(product, region, DateOnly.Parse(date), qty, price);

    private static readonly Sale[] Sample =
    [
        S("Chair", "North", "2026-01-10", 2, 50m),   // 100
        S("Chair", "South", "2026-01-20", 1, 50m),   // 50
        S("Table", "North", "2026-03-05", 1, 120m),  // 120
        S("Lamp", "South", "2026-03-06", 5, 10m),    // 50
        S("Lamp", "North", "2026-03-07", 4, 10m),    // 40
    ];

    [Fact]
    public void Total_SumsRevenue()
    {
        Assert.Equal(360m, SalesAnalyzer.TotalRevenue(Sample));
        Assert.Equal(0m, SalesAnalyzer.TotalRevenue([]));
    }

    [Fact]
    public void Total_UsesDecimalPrecision()
    {
        var sales = Enumerable.Range(0, 10).Select(_ => S("A", "N", "2026-01-01", 1, 0.1m));

        Assert.Equal(1.0m, SalesAnalyzer.TotalRevenue(sales));
    }

    [Fact]
    public void AllMethods_RejectNull()
    {
        Assert.Throws<ArgumentNullException>(() => SalesAnalyzer.TotalRevenue(null!));
        Assert.Throws<ArgumentNullException>(() => SalesAnalyzer.TopProducts(null!, 1));
        Assert.Throws<ArgumentNullException>(() => SalesAnalyzer.MonthlyRevenue(null!));
        Assert.Throws<ArgumentNullException>(() => SalesAnalyzer.BestRegionPerProduct(null!));
    }

    [Fact]
    public void TopProducts_OrdersByRevenue()
    {
        var top = SalesAnalyzer.TopProducts(Sample, 2);

        Assert.Equal(
            [new ProductRevenue("Chair", 150m), new ProductRevenue("Table", 120m)],
            top);
    }

    [Fact]
    public void TopProducts_TieBrokenByName_RegardlessOfInputOrder()
    {
        var sales = new[]
        {
            S("Zeta", "N", "2026-01-01", 1, 10m),
            S("Alpha", "N", "2026-01-01", 1, 10m),
            S("Beta", "N", "2026-01-01", 1, 10m),
        };

        Assert.Equal(["Alpha", "Beta", "Zeta"], SalesAnalyzer.TopProducts(sales, 3).Select(p => p.Product));
        Assert.Equal(["Alpha", "Beta", "Zeta"], SalesAnalyzer.TopProducts(sales.AsEnumerable().Reverse(), 3).Select(p => p.Product));
    }

    [Fact]
    public void TopProducts_FewerThanN_ReturnsAll_AndValidatesN()
    {
        Assert.Equal(3, SalesAnalyzer.TopProducts(Sample, 100).Count);
        Assert.Empty(SalesAnalyzer.TopProducts([], 3));
        Assert.Throws<ArgumentOutOfRangeException>(() => SalesAnalyzer.TopProducts(Sample, 0));
    }

    [Fact]
    public void Monthly_FillsEmptyMonthsWithZero()
    {
        var months = SalesAnalyzer.MonthlyRevenue(Sample);

        Assert.Equal(
            [new MonthRevenue(2026, 1, 150m), new MonthRevenue(2026, 2, 0m), new MonthRevenue(2026, 3, 210m)],
            months);
    }

    [Fact]
    public void Monthly_AcrossYears_Ordered()
    {
        var sales = new[]
        {
            S("A", "N", "2026-02-10", 1, 5m),
            S("A", "N", "2025-11-10", 1, 3m),
        };

        var months = SalesAnalyzer.MonthlyRevenue(sales);

        Assert.Equal(
            [
                new MonthRevenue(2025, 11, 3m), new MonthRevenue(2025, 12, 0m),
                new MonthRevenue(2026, 1, 0m), new MonthRevenue(2026, 2, 5m),
            ],
            months);
    }

    [Fact]
    public void Monthly_Empty_IsEmpty() => Assert.Empty(SalesAnalyzer.MonthlyRevenue([]));

    [Fact]
    public void BestRegion_PicksHighestRevenue()
    {
        var best = SalesAnalyzer.BestRegionPerProduct(Sample);

        Assert.Equal("North", best["Chair"]);
        Assert.Equal("North", best["Table"]);
        Assert.Equal("South", best["Lamp"]);
        Assert.Equal(3, best.Count);
    }

    [Fact]
    public void BestRegion_TieBrokenByRegionName()
    {
        var sales = new[]
        {
            S("A", "West", "2026-01-01", 1, 10m),
            S("A", "East", "2026-01-01", 1, 10m),
        };

        Assert.Equal("East", SalesAnalyzer.BestRegionPerProduct(sales)["A"]);
        Assert.Equal("East", SalesAnalyzer.BestRegionPerProduct(sales.AsEnumerable().Reverse())["A"]);
    }

    [Fact]
    public void InputIsNotModified()
    {
        var copy = Sample.ToArray();

        SalesAnalyzer.TopProducts(Sample, 3);
        SalesAnalyzer.MonthlyRevenue(Sample);

        Assert.Equal(copy, Sample);
    }
}
