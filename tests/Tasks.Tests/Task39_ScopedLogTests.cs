using System.Text;
using Tasks.Task39_Disposable;

namespace Tasks.Tests;

public class Task39_ScopedLogTests
{
    [Fact]
    public void Using_WritesEnterAndExit()
    {
        var log = new List<string>();

        using (new ScopedLog(log, "load"))
        {
            Assert.Equal(["enter load"], log);
        }

        Assert.Equal(["enter load", "exit load"], log);
    }

    [Fact]
    public void Dispose_IsIdempotent()
    {
        var log = new List<string>();
        var scope = new ScopedLog(log, "x");

        scope.Dispose();
        scope.Dispose();

        Assert.Equal(["enter x", "exit x"], log);
    }

    [Fact]
    public void Nested_ScopesCloseInReverseOrder()
    {
        var log = new List<string>();

        Scopes.RunWithLog(log, "outer", () => Scopes.RunWithLog(log, "inner", () => log.Add("work")));

        Assert.Equal(["enter outer", "enter inner", "work", "exit inner", "exit outer"], log);
    }

    [Fact]
    public void RunWithLog_ExitIsLogged_WhenActionThrows()
    {
        var log = new List<string>();
        var error = new InvalidOperationException("boom");

        var thrown = Assert.Throws<InvalidOperationException>(
            () => Scopes.RunWithLog(log, "job", () => throw error));

        Assert.Same(error, thrown);
        Assert.Equal(["enter job", "exit job"], log);
    }

    [Fact]
    public void NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => new ScopedLog(null!, "x"));
        Assert.Throws<ArgumentNullException>(() => new ScopedLog([], null!));
        Assert.Throws<ArgumentNullException>(() => Scopes.RunWithLog([], "x", null!));
        Assert.Throws<ArgumentNullException>(() => Scopes.CountLines(null!));
    }

    [Theory]
    [InlineData("", 0)]
    [InlineData("one", 1)]
    [InlineData("a\n", 1)]
    [InlineData("a\nb\r\nc", 3)]
    [InlineData("\n\n", 2)]
    public void CountLines(string text, int expected)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(text));

        Assert.Equal(expected, Scopes.CountLines(stream));
    }

    [Fact]
    public void CountLines_LeavesStreamOpen()
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("a\nb"));

        Scopes.CountLines(stream);

        Assert.True(stream.CanRead);
        Assert.Equal(3, stream.Position);
    }
}
