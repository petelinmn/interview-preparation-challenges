using Tasks.Task48_ValueSemantics;

namespace Tasks.Tests;

public class Task48_ValueSemanticsTests
{
    [Fact]
    public void Increment_ChangesCallersVariable()
    {
        var x = 5;

        ValueSemantics.Increment(ref x);
        ValueSemantics.Increment(ref x);

        Assert.Equal(7, x);
    }

    [Fact]
    public void Swap_ExchangesVariables()
    {
        int a = 1, b = 2;

        ValueSemantics.Swap(ref a, ref b);

        Assert.Equal((2, 1), (a, b));
    }

    [Fact]
    public void Swap_WorksOnArrayElements()
    {
        var data = new[] { 10, 20, 30 };

        ValueSemantics.Swap(ref data[0], ref data[2]);

        Assert.Equal([30, 20, 10], data);
    }

    [Fact]
    public void DivRem()
    {
        var quotient = ValueSemantics.DivRem(17, 5, out var remainder);

        Assert.Equal(3, quotient);
        Assert.Equal(2, remainder);
        Assert.Throws<DivideByZeroException>(() => ValueSemantics.DivRem(1, 0, out _));
    }

    [Theory]
    [InlineData("42", true, 42)]
    [InlineData(" 7 ", true, 7)]
    [InlineData("1", true, 1)]
    [InlineData("0", false, 0)]
    [InlineData("-5", false, 0)]
    [InlineData("abc", false, 0)]
    [InlineData("3.5", false, 0)]
    [InlineData("99999999999", false, 0)]
    [InlineData("", false, 0)]
    [InlineData(null, false, 0)]
    public void TryParsePositive(string? text, bool expected, int expectedValue)
    {
        Assert.Equal(expected, ValueSemantics.TryParsePositive(text, out var value));
        Assert.Equal(expectedValue, value);
    }

    [Fact]
    public void ResetToOrigin_ChangesCallersVariable()
    {
        var p = new Point2D(3, 4);

        ValueSemantics.ResetToOrigin(ref p);

        Assert.Equal(new Point2D(0, 0), p);
    }

    [Fact]
    public void Point_Moved_ReturnsNewValue_OriginalIsUnchanged()
    {
        var p = new Point2D(1, 2);

        var moved = p.Moved(2, -1);

        Assert.Equal(new Point2D(3, 1), moved);
        Assert.Equal(new Point2D(1, 2), p);
    }

    [Fact]
    public void Point_StructsAreCopiedOnAssignment()
    {
        var a = new Point2D(1, 1);
        var b = a;

        b = b.Moved(5, 5);

        Assert.Equal(1, a.X);
        Assert.Equal(6, b.X);
    }

    [Fact]
    public void Point_DistanceTo()
    {
        Assert.Equal(5.0, new Point2D(0, 0).DistanceTo(new Point2D(3, 4)), 10);
        Assert.Equal(0.0, new Point2D(2, 2).DistanceTo(new Point2D(2, 2)));
    }

    [Fact]
    public void Point_HasValueEquality()
    {
        Assert.Equal(new Point2D(1, 2), new Point2D(1, 2));
        Assert.True(new Point2D(1, 2) == new Point2D(1, 2));
        Assert.NotEqual(new Point2D(1, 2), new Point2D(2, 1));
        Assert.Equal(new Point2D(1, 2).GetHashCode(), new Point2D(1, 2).GetHashCode());
    }
}
