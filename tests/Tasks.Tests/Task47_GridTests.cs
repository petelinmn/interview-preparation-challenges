using Tasks.Task47_Grid;

namespace Tasks.Tests;

public class Task47_GridTests
{
    [Fact]
    public void NewGrid_HasSizeAndDefaults()
    {
        var grid = new Grid<int>(3, 2);

        Assert.Equal(3, grid.Width);
        Assert.Equal(2, grid.Height);
        Assert.Equal(0, grid[2, 1]);
        Assert.Null(new Grid<string>(1, 1)[0, 0]);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(-1, 5)]
    public void InvalidSize_Throws(int width, int height) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new Grid<int>(width, height));

    [Fact]
    public void Indexer_ReadsAndWrites_WithoutCellsOverlapping()
    {
        var grid = new Grid<int>(3, 2);

        for (var y = 0; y < 2; y++)
            for (var x = 0; x < 3; x++)
                grid[x, y] = y * 10 + x;

        Assert.Equal(0, grid[0, 0]);
        Assert.Equal(2, grid[2, 0]);
        Assert.Equal(10, grid[0, 1]);
        Assert.Equal(12, grid[2, 1]);
    }

    [Theory]
    [InlineData(3, 0)]
    [InlineData(-1, 0)]
    [InlineData(0, 2)]
    [InlineData(0, -1)]
    public void Indexer_OutOfBounds_Throws(int x, int y)
    {
        var grid = new Grid<int>(3, 2);

        Assert.Throws<ArgumentOutOfRangeException>(() => grid[x, y]);
        Assert.Throws<ArgumentOutOfRangeException>(() => grid[x, y] = 1);
        Assert.False(grid.InBounds(x, y));
    }

    [Fact]
    public void InBounds_CornersAreInside()
    {
        var grid = new Grid<int>(3, 2);

        Assert.True(grid.InBounds(0, 0));
        Assert.True(grid.InBounds(2, 1));
    }

    [Fact]
    public void Fill()
    {
        var grid = new Grid<string>(2, 2);

        grid.Fill("x");

        Assert.All(new[] { (0, 0), (1, 0), (0, 1), (1, 1) }, p => Assert.Equal("x", grid[p.Item1, p.Item2]));
    }

    [Fact]
    public void Row_ReturnsCopy()
    {
        var grid = new Grid<int>(3, 2);
        for (var x = 0; x < 3; x++) grid[x, 1] = x + 1;

        var row = grid.Row(1);

        Assert.Equal([1, 2, 3], row);
        ((int[])row)[0] = 99;
        Assert.Equal(1, grid[0, 1]);
        Assert.Throws<ArgumentOutOfRangeException>(() => grid.Row(2));
        Assert.Throws<ArgumentOutOfRangeException>(() => grid.Row(-1));
    }

    [Fact]
    public void Transposed_SwapsAxes_AndKeepsOriginal()
    {
        var grid = new Grid<int>(3, 2);
        for (var y = 0; y < 2; y++)
            for (var x = 0; x < 3; x++)
                grid[x, y] = y * 10 + x;

        var t = grid.Transposed();

        Assert.Equal((2, 3), (t.Width, t.Height));
        for (var y = 0; y < 2; y++)
            for (var x = 0; x < 3; x++)
                Assert.Equal(grid[x, y], t[y, x]);
        Assert.Equal((3, 2), (grid.Width, grid.Height));
        t[0, 0] = 777;
        Assert.Equal(0, grid[0, 0]);
    }
}
