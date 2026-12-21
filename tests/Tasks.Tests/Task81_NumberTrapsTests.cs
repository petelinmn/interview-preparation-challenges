using Tasks.Task81_Numbers;

namespace Tasks.Tests;

public class Task81_NumberTrapsTests
{
    [Theory]
    [InlineData(7, 3, 1)]
    [InlineData(-1, 3, 2)]
    [InlineData(-6, 3, 0)]
    [InlineData(0, 5, 0)]
    [InlineData(-7, 5, 3)]
    public void Mod_IsNeverNegative(int a, int b, int expected) => Assert.Equal(expected, NumberTraps.Mod(a, b));

    [Theory]
    [InlineData(5, 0)]
    [InlineData(5, -2)]
    public void Mod_InvalidDivisor_Throws(int a, int b) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => NumberTraps.Mod(a, b));

    [Theory]
    [InlineData(7, 2, 4)]
    [InlineData(6, 2, 3)]
    [InlineData(0, 5, 0)]
    [InlineData(1, 100, 1)]
    [InlineData(int.MaxValue, 2, 1073741824)]
    [InlineData(int.MaxValue, int.MaxValue, 1)]
    public void DivideRoundUp(int a, int b, int expected) => Assert.Equal(expected, NumberTraps.DivideRoundUp(a, b));

    [Fact]
    public void DivideRoundUp_InvalidArguments_Throw()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NumberTraps.DivideRoundUp(-1, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => NumberTraps.DivideRoundUp(1, 0));
    }

    [Theory]
    [InlineData(int.MaxValue, int.MaxValue, int.MaxValue)]
    [InlineData(int.MinValue, int.MinValue, int.MinValue)]
    [InlineData(-3, 0, -2)]
    [InlineData(1, 2, 1)]
    [InlineData(10, 20, 15)]
    [InlineData(int.MaxValue, int.MinValue, -1)]
    public void Average_NoOverflow_RoundsDown(int a, int b, int expected) =>
        Assert.Equal(expected, NumberTraps.Average(a, b));

    [Fact]
    public void NearlyEqual_Basics()
    {
        Assert.True(NumberTraps.NearlyEqual(0.1 + 0.2, 0.3));
        Assert.False(0.1 + 0.2 == 0.3); // напоминание, почему метод нужен
        Assert.True(NumberTraps.NearlyEqual(1e10, 1e10 + 1));
        Assert.False(NumberTraps.NearlyEqual(1.0, 1.001));
    }

    [Fact]
    public void NearlyEqual_NearZero_UsesAbsoluteTolerance()
    {
        Assert.True(NumberTraps.NearlyEqual(0, 1e-15));
        Assert.False(NumberTraps.NearlyEqual(1e-10, 2e-10));
    }

    [Fact]
    public void NearlyEqual_SpecialValues()
    {
        Assert.False(NumberTraps.NearlyEqual(double.NaN, double.NaN));
        Assert.False(NumberTraps.NearlyEqual(double.NaN, 1));
        Assert.True(NumberTraps.NearlyEqual(double.PositiveInfinity, double.PositiveInfinity));
        Assert.False(NumberTraps.NearlyEqual(double.PositiveInfinity, double.NegativeInfinity));
        Assert.False(NumberTraps.NearlyEqual(double.PositiveInfinity, double.MaxValue));
    }

    [Theory]
    [InlineData("2.345", "2.35")]
    [InlineData("2.355", "2.36")]
    [InlineData("-2.345", "-2.35")]
    [InlineData("2.344", "2.34")]
    [InlineData("0.125", "0.13")]
    [InlineData("1", "1.00")]
    public void RoundMoney_MidpointAwayFromZero(string input, string expected) =>
        Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture),
            NumberTraps.RoundMoney(decimal.Parse(input, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void CheckedAdd()
    {
        Assert.Equal(5, NumberTraps.CheckedAdd(2, 3));
        Assert.Throws<OverflowException>(() => NumberTraps.CheckedAdd(int.MaxValue, 1));
        Assert.Throws<OverflowException>(() => NumberTraps.CheckedAdd(int.MinValue, -1));
    }
}
