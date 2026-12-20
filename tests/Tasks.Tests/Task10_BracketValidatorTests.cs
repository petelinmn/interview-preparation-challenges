using Tasks.Task10_Brackets;

namespace Tasks.Tests;

public class Task10_BracketValidatorTests
{
    [Fact]
    public void Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => BracketValidator.IsBalanced(null!));
        Assert.Throws<ArgumentNullException>(() => BracketValidator.FindFirstError(null!));
    }

    // ------------------------------------------------------------ IsBalanced

    [Theory]
    [InlineData("")]
    [InlineData("()")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("()[]{}")]
    [InlineData("([]{})")]
    [InlineData("{[()()]}")]
    [InlineData("no brackets at all")]
    [InlineData("{ items[(i + 1)] }")]
    [InlineData("((((((((((()))))))))))")]
    public void Balanced(string text)
    {
        Assert.True(BracketValidator.IsBalanced(text));
        Assert.Equal(-1, BracketValidator.FindFirstError(text));
    }

    [Theory]
    [InlineData("(")]
    [InlineData(")")]
    [InlineData(")(")]
    [InlineData("(]")]
    [InlineData("([)]")]   // счётчики по видам сходятся, но порядок неверный
    [InlineData("(()")]
    [InlineData("())")]
    [InlineData("{[}]")]
    [InlineData("items[i)")]
    public void NotBalanced(string text)
    {
        Assert.False(BracketValidator.IsBalanced(text));
        Assert.NotEqual(-1, BracketValidator.FindFirstError(text));
    }

    // -------------------------------------------------------- FindFirstError

    [Theory]
    [InlineData(")", 0)]
    [InlineData("a)", 1)]
    [InlineData("(]", 1)]
    [InlineData("([)]", 2)]
    [InlineData("())", 2)]
    [InlineData("()]()", 2)]
    [InlineData("{ items[(i + 1]) }", 14)]
    public void FindFirstError_WrongClosing_ReturnsItsIndex(string text, int expected)
    {
        Assert.Equal(expected, BracketValidator.FindFirstError(text));
    }

    [Theory]
    [InlineData("(", 0)]
    [InlineData("x((", 1)]
    [InlineData("(()", 0)]
    [InlineData("()(", 2)]
    [InlineData("[]{[(", 2)]   // самая ЛЕВАЯ незакрытая, а не последняя
    public void FindFirstError_Unclosed_ReturnsLeftmostUnclosed(string text, int expected)
    {
        Assert.Equal(expected, BracketValidator.FindFirstError(text));
    }

    [Fact]
    public void FindFirstError_WrongClosingBeforeEnd_WinsOverUnclosed()
    {
        // Ошибка в позиции 2 встретилась раньше, чем кончился текст
        Assert.Equal(2, BracketValidator.FindFirstError("((]"));
    }

    [Fact]
    public void OtherCharacters_AreIgnored()
    {
        Assert.True(BracketValidator.IsBalanced("<>\"'«»")); // это не скобки по условию
        Assert.Equal(-1, BracketValidator.FindFirstError("if (a < b) { x = arr[0]; }"));
    }

    // ------------------------------------------------------- большие входы

    [Fact(Timeout = 5_000)]
    public async Task MillionNestedBrackets_NoStackOverflow()
    {
        const int depth = 1_000_000;
        var text = new string('(', depth) + new string(')', depth);

        await Task.Run(() =>
        {
            Assert.True(BracketValidator.IsBalanced(text));
            Assert.Equal(0, BracketValidator.FindFirstError(text[..^1])); // одна не закрыта — самая левая
        });
    }

    [Fact(Timeout = 5_000)]
    public async Task LongFlatString_IsLinear()
    {
        var text = string.Concat(Enumerable.Repeat("()[]{}", 500_000));

        await Task.Run(() =>
        {
            for (var i = 0; i < 5; i++)
                Assert.True(BracketValidator.IsBalanced(text));
        });
    }
}
