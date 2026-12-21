using Tasks.Task29_SpanParser;

namespace Tasks.Tests;

public class Task29_KeyValueParserTests
{
    // ref struct нельзя передавать в Assert.Equal<T>, поэтому сводим результат к string.
    private static string? Get(string input, string key) =>
        KeyValueParser.TryGetValue(input, key, out var value) ? value.ToString() : null;

    [Fact]
    public void FindsValue() => Assert.Equal("admin", Get("user=42;role=admin;retries=3", "role"));

    [Fact]
    public void MissingKey_ReturnsFalse() => Assert.Null(Get("a=1;b=2", "c"));

    [Fact]
    public void EmptyInput_ReturnsFalse()
    {
        Assert.Null(Get("", "a"));
        Assert.Equal(0, KeyValueParser.SumInts(""));
    }

    [Fact]
    public void KeyIsCaseInsensitive() => Assert.Equal("1", Get("Name=1", "nAME"));

    [Fact]
    public void WhitespaceIsTrimmed()
    {
        Assert.Equal("v", Get("  a  =  v  ; b = w ", "a"));
        Assert.Equal("w", Get("  a  =  v  ; b = w ", " b "));
    }

    [Fact]
    public void FirstDuplicateWins() => Assert.Equal("1", Get("a=1;a=2", "a"));

    [Fact]
    public void ValueMayBeEmpty_OrContainEquals()
    {
        Assert.Equal("", Get("a=;b=c", "a"));
        Assert.Equal("b=c", Get("a=b=c", "a"));
    }

    [Fact]
    public void BrokenFragments_AreSkipped()
    {
        Assert.Equal("5", Get(";;novalue;=1; ;a=5", "a"));
        Assert.Null(Get("=1", ""));
        Assert.Null(Get("a=1", ""));
    }

    [Fact]
    public void LastPair_WithoutTrailingSemicolon() => Assert.Equal("3", Get("a=1;b=2;c=3", "c"));

    [Fact]
    public void WorksWithCharArray()
    {
        var buffer = "x=10;y=20".ToCharArray();

        Assert.True(KeyValueParser.TryGetValue(buffer, "y", out var value));
        Assert.Equal("20", value.ToString());
    }

    [Fact]
    public void SumInts_SkipsNonNumbers_CountsDuplicates()
    {
        Assert.Equal(20, KeyValueParser.SumInts("a=1;b= 22 ;c=x;;d=-3;e;a=0;f=99999999999"));
        Assert.Equal(4, KeyValueParser.SumInts("a=2;a=2"));
    }

    [Fact]
    public void SumInts_DoesNotOverflowInt() =>
        Assert.Equal(2L * int.MaxValue, KeyValueParser.SumInts($"a={int.MaxValue};b={int.MaxValue}"));

    [Fact]
    public void NoAllocations()
    {
        const string input = "user=42; role=admin; retries=3; name = Ivan Petrov ;x=1;y=2;z=3";

        // прогрев: JIT и статические данные не должны попасть в замер
        KeyValueParser.TryGetValue(input, "z", out _);
        KeyValueParser.SumInts(input);

        var before = GC.GetAllocatedBytesForCurrentThread();
        long sink = 0;
        for (var i = 0; i < 1_000; i++)
        {
            if (KeyValueParser.TryGetValue(input, "z", out var value))
                sink += value.Length;
            sink += KeyValueParser.SumInts(input);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(1_000 * (1 + 42 + 3 + 1 + 2 + 3), sink);
        Assert.Equal(0, allocated);
    }
}
