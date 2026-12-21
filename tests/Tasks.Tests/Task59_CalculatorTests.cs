using System.Globalization;
using Tasks.Task59_Calculator;

namespace Tasks.Tests;

public class Task59_CalculatorTests
{
    [Theory]
    [InlineData("42", 42)]
    [InlineData("1 + 2", 3)]
    [InlineData("2 + 3 * 4", 14)]
    [InlineData("(2 + 3) * 4", 20)]
    [InlineData("2 * 3 + 4 * 5", 26)]
    [InlineData("10 - 4 - 3", 3)]
    [InlineData("100 / 10 / 5", 2)]
    [InlineData("10 / 4", 2.5)]
    [InlineData("2 * (3 + 4) - 5 / 2", 11.5)]
    [InlineData("((2))", 2)]
    [InlineData("  7  *  ( 1 +  1 ) ", 14)]
    [InlineData("0.5 + .5 + 1.", 2)]
    public void Evaluate(string expression, double expected) =>
        Assert.Equal(expected, Calculator.Evaluate(expression), 10);

    [Theory]
    [InlineData("-5", -5)]
    [InlineData("+5", 5)]
    [InlineData("-(1 + 2)", -3)]
    [InlineData("2 * -3", -6)]
    [InlineData("--3", 3)]
    [InlineData("-2 * -2", 4)]
    [InlineData("5 - -2", 7)]
    [InlineData("-(-(3))", 3)]
    public void UnaryOperators(string expression, double expected) =>
        Assert.Equal(expected, Calculator.Evaluate(expression), 10);

    [Fact]
    public void Decimals_UseInvariantCulture()
    {
        var saved = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("ru-RU");

            Assert.Equal(0.3, Calculator.Evaluate("0.1 + 0.2"), 10);
        }
        finally
        {
            CultureInfo.CurrentCulture = saved;
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("2 +")]
    [InlineData("* 3")]
    [InlineData("(2")]
    [InlineData("2)")]
    [InlineData("()")]
    [InlineData("2 3")]
    [InlineData("abc")]
    [InlineData("2 $ 3")]
    [InlineData("1.2.3")]
    [InlineData("2 ** 3")]
    [InlineData("2 + * 3")]
    [InlineData(".")]
    public void SyntaxErrors_ThrowFormatException(string expression) =>
        Assert.Throws<FormatException>(() => Calculator.Evaluate(expression));

    [Theory]
    [InlineData("1 / 0")]
    [InlineData("1 / (2 - 2)")]
    [InlineData("5 / 0.0")]
    public void DivisionByZero_Throws(string expression) =>
        Assert.Throws<DivideByZeroException>(() => Calculator.Evaluate(expression));

    [Fact]
    public void Null_Throws() => Assert.Throws<ArgumentNullException>(() => Calculator.Evaluate(null!));

    [Fact(Timeout = 10_000)]
    public async Task LongChain_DoesNotOverflowTheStack() => await Task.Run(() =>
    {
        var expression = string.Join("+", Enumerable.Repeat("1", 100_000));

        Assert.Equal(100_000, Calculator.Evaluate(expression));
    });
}
