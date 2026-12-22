using System.Globalization;
using Tasks.Task40_Exceptions;

namespace Tasks.Tests;

public class Task40_AgeParserTests
{
    [Theory]
    [InlineData("0", 0)]
    [InlineData("42", 42)]
    [InlineData(" 42 ", 42)]
    [InlineData("150", 150)]
    public void Parse_ValidAge(string text, int expected) => Assert.Equal(expected, AgeParser.Parse(text));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Parse_Missing(string? text)
    {
        var error = Assert.Throws<ValidationException>(() => AgeParser.Parse(text));

        Assert.Equal("Age is required", error.Message);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("4 2")]
    [InlineData("4.5")]
    [InlineData("99999999999")]
    public void Parse_NotANumber_KeepsInnerException(string text)
    {
        var error = Assert.Throws<ValidationException>(() => AgeParser.Parse(text));

        Assert.Equal("Age must be a number", error.Message);
        Assert.IsAssignableFrom<Exception>(error.InnerException);
    }

    [Fact]
    public void Parse_NotANumber_InnerExceptionIsTheOriginalOne()
    {
        Assert.IsType<FormatException>(Assert.Throws<ValidationException>(() => AgeParser.Parse("abc")).InnerException);
        Assert.IsType<OverflowException>(Assert.Throws<ValidationException>(() => AgeParser.Parse("99999999999")).InnerException);
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("151")]
    public void Parse_OutOfRange(string text)
    {
        var error = Assert.Throws<ValidationException>(() => AgeParser.Parse(text));

        Assert.Equal("Age must be between 0 and 150", error.Message);
        Assert.Null(error.InnerException);
    }

    [Fact]
    public void Parse_IgnoresCurrentCulture()
    {
        var saved = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("ar-SA");

            Assert.Equal(25, AgeParser.Parse("25"));
        }
        finally
        {
            CultureInfo.CurrentCulture = saved;
        }
    }

    [Fact]
    public void TryParse_Success()
    {
        Assert.True(AgeParser.TryParse("30", out var age, out var error));
        Assert.Equal(30, age);
        Assert.Null(error);
    }

    [Theory]
    [InlineData("abc", "Age must be a number")]
    [InlineData("200", "Age must be between 0 and 150")]
    [InlineData(null, "Age is required")]
    public void TryParse_Failure(string? text, string message)
    {
        Assert.False(AgeParser.TryParse(text, out var age, out var error));
        Assert.Equal(0, age);
        Assert.Equal(message, error);
    }

    [Fact]
    public void RunWithCleanup_RunsCleanup_OnSuccess()
    {
        var log = new List<string>();

        AgeParser.RunWithCleanup(() => log.Add("action"), () => log.Add("cleanup"));

        Assert.Equal(["action", "cleanup"], log);
    }

    [Fact]
    public void RunWithCleanup_RunsCleanup_AndRethrowsSameException()
    {
        var log = new List<string>();
        var error = new InvalidOperationException("boom");

        var thrown = Assert.Throws<InvalidOperationException>(() => AgeParser.RunWithCleanup(
            () => throw error,
            () => log.Add("cleanup")));

        Assert.Same(error, thrown);
        Assert.Equal(["cleanup"], log);
    }
}
