using Tasks.Task147_Neighbors;

namespace Tasks.Tests;

public class Task147_NeighborsTests
{
    private static OrderedPoints Sample()
    {
        var p = new OrderedPoints();
        foreach (var x in new[] { 10, 20, 30, 40 })
            p.Add(x);
        return p;
    }

    [Fact]
    public void Add_IgnoresDuplicates()
    {
        var p = new OrderedPoints();
        Assert.True(p.Add(1));
        Assert.False(p.Add(1));
    }

    [Theory]
    [InlineData(5, null)]
    [InlineData(10, 10)]
    [InlineData(25, 20)]
    [InlineData(40, 40)]
    [InlineData(99, 40)]
    public void Floor(int x, int? expected) => Assert.Equal(expected, Sample().Floor(x));

    [Theory]
    [InlineData(5, 10)]
    [InlineData(10, 10)]
    [InlineData(25, 30)]
    [InlineData(40, 40)]
    [InlineData(41, null)]
    public void Ceiling(int x, int? expected) => Assert.Equal(expected, Sample().Ceiling(x));

    [Theory]
    [InlineData(10, null)]
    [InlineData(11, 10)]
    [InlineData(30, 20)]
    [InlineData(99, 40)]
    public void Lower(int x, int? expected) => Assert.Equal(expected, Sample().Lower(x));

    [Theory]
    [InlineData(5, 10)]
    [InlineData(10, 20)]
    [InlineData(39, 40)]
    [InlineData(40, null)]
    public void Higher(int x, int? expected) => Assert.Equal(expected, Sample().Higher(x));

    [Theory]
    [InlineData(1, 10)]
    [InlineData(14, 10)]
    [InlineData(15, 10)]   // ничья -> меньший
    [InlineData(16, 20)]
    [InlineData(100, 40)]
    public void Nearest(int x, int? expected) => Assert.Equal(expected, Sample().Nearest(x));

    [Fact]
    public void Empty_ReturnsNull_AndZero()
    {
        var p = new OrderedPoints();
        Assert.Null(p.Floor(0));
        Assert.Null(p.Ceiling(0));
        Assert.Null(p.Lower(0));
        Assert.Null(p.Higher(0));
        Assert.Null(p.Nearest(0));
        Assert.Equal(0, p.CountInRange(-5, 5));
    }

    [Fact]
    public void ExtremeValues_DoNotOverflow()
    {
        var p = new OrderedPoints();
        p.Add(int.MinValue);
        p.Add(int.MaxValue);

        Assert.Equal(int.MinValue, p.Lower(0));
        Assert.Equal(int.MaxValue, p.Higher(0));
        Assert.Null(p.Lower(int.MinValue));
        Assert.Null(p.Higher(int.MaxValue));
        Assert.Equal(int.MinValue, p.Nearest(-1));
        Assert.Equal(int.MaxValue, p.Nearest(1));
        Assert.Equal(2, p.CountInRange(int.MinValue, int.MaxValue));
    }

    [Theory]
    [InlineData(10, 40, 4)]
    [InlineData(11, 39, 2)]
    [InlineData(21, 29, 0)]
    [InlineData(40, 10, 0)]
    [InlineData(-5, 5, 0)]
    [InlineData(30, 30, 1)]
    public void CountInRange(int lo, int hi, int expected) => Assert.Equal(expected, Sample().CountInRange(lo, hi));

    [Fact]
    public void RandomQueries_MatchLinearScan()
    {
        var rnd = new Random(5);
        var values = Enumerable.Range(0, 200).Select(_ => rnd.Next(-500, 500)).ToList();
        var p = new OrderedPoints();
        foreach (var v in values)
            p.Add(v);
        var distinct = values.Distinct().OrderBy(v => v).ToList();

        for (var q = -520; q <= 520; q++)
        {
            Assert.Equal(distinct.Where(v => v <= q).Select(v => (int?)v).LastOrDefault(), p.Floor(q));
            Assert.Equal(distinct.Where(v => v >= q).Select(v => (int?)v).FirstOrDefault(), p.Ceiling(q));
            Assert.Equal(distinct.Where(v => v < q).Select(v => (int?)v).LastOrDefault(), p.Lower(q));
            Assert.Equal(distinct.Where(v => v > q).Select(v => (int?)v).FirstOrDefault(), p.Higher(q));
            var near = distinct.OrderBy(v => Math.Abs((long)v - q)).ThenBy(v => v).First();
            Assert.Equal(near, p.Nearest(q));
            Assert.Equal(distinct.Count(v => v >= q && v <= q + 50), p.CountInRange(q, q + 50));
        }
    }
}
