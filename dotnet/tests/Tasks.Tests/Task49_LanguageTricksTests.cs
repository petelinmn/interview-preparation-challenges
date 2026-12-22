using Tasks.Task49_ParamsAndLocals;

namespace Tasks.Tests;

public class Task49_LanguageTricksTests
{
    [Fact]
    public void Sum_AcceptsAnyNumberOfArguments()
    {
        Assert.Equal(0, LanguageTricks.Sum());
        Assert.Equal(5, LanguageTricks.Sum(5));
        Assert.Equal(6, LanguageTricks.Sum(1, 2, 3));
        Assert.Equal(10, LanguageTricks.Sum(new[] { 1, 2, 3, 4 }));
    }

    [Fact]
    public void Sum_DoesNotOverflowInt() =>
        Assert.Equal(2L * int.MaxValue, LanguageTricks.Sum(int.MaxValue, int.MaxValue));

    [Fact]
    public void Join()
    {
        Assert.Equal("", LanguageTricks.Join());
        Assert.Equal("a, b, c", LanguageTricks.Join(", ", "a", "b", "c"));
        Assert.Equal("a-b", LanguageTricks.Join("-", "a", "b"));
    }

    [Fact]
    public void Join_NamedArguments()
    {
        Assert.Equal("x|y", LanguageTricks.Join(separator: "|", parts: ["x", "y"]));
        Assert.Equal("x, y", LanguageTricks.Join(parts: ["x", "y"]));
    }

    [Fact]
    public void Join_SingleArgument_IsTheSeparator() => Assert.Equal("", LanguageTricks.Join("-"));

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(5, 120)]
    [InlineData(10, 3_628_800)]
    [InlineData(20, 2_432_902_008_176_640_000)]
    public void Factorial(int n, long expected) => Assert.Equal(expected, LanguageTricks.Factorial(n));

    [Theory]
    [InlineData(21)]
    [InlineData(100)]
    public void Factorial_Overflow_Throws(int n) =>
        Assert.Throws<OverflowException>(() => LanguageTricks.Factorial(n));

    [Fact]
    public void Factorial_Negative_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => LanguageTricks.Factorial(-1));

    [Fact]
    public void PrimesUpTo()
    {
        Assert.Equal([2, 3, 5, 7, 11, 13, 17, 19], LanguageTricks.PrimesUpTo(20));
        Assert.Equal([2], LanguageTricks.PrimesUpTo(2));
        Assert.Empty(LanguageTricks.PrimesUpTo(1));
        Assert.Empty(LanguageTricks.PrimesUpTo(-5));
        Assert.Equal(168, LanguageTricks.PrimesUpTo(1000).Count);
    }
}
