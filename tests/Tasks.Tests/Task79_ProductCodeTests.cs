using Tasks.Task79_Equality;

namespace Tasks.Tests;

public class Task79_ProductCodeTests
{
    [Fact]
    public void Validation()
    {
        Assert.Throws<ArgumentNullException>(() => new ProductCode(null!, 1));
        Assert.Throws<ArgumentException>(() => new ProductCode("  ", 1));
        Assert.Throws<ArgumentException>(() => new ProductCode("", 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ProductCode("AB", -1));
    }

    [Fact]
    public void Properties()
    {
        var code = new ProductCode("ab", 12);

        Assert.Equal("ab", code.Prefix);
        Assert.Equal(12, code.Number);
    }

    [Fact]
    public void EqualsIgnoresPrefixCase()
    {
        var a = new ProductCode("ab", 12);
        var b = new ProductCode("AB", 12);

        Assert.True(a.Equals(b));
        Assert.True(a.Equals((object)b));
        Assert.True(a == b);
        Assert.False(a != b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void DifferentNumberOrPrefix_AreNotEqual()
    {
        var a = new ProductCode("AB", 12);

        Assert.False(a == new ProductCode("AB", 13));
        Assert.False(a == new ProductCode("AC", 12));
        Assert.True(a != new ProductCode("AC", 12));
    }

    [Fact]
    public void NullHandling()
    {
        var a = new ProductCode("AB", 1);
        ProductCode? nothing = null;

        Assert.False(a.Equals(null));
        Assert.False(a == nothing);
        Assert.False(nothing == a);
        Assert.True(a != nothing);
        Assert.True(nothing == null);
        Assert.False(a.Equals("AB-0001"));
    }

    [Fact]
    public void WorksAsDictionaryKey()
    {
        var dict = new Dictionary<ProductCode, string> { [new ProductCode("ab", 1)] = "first" };

        Assert.Equal("first", dict[new ProductCode("AB", 1)]);
        Assert.False(dict.ContainsKey(new ProductCode("AB", 2)));
    }

    [Fact]
    public void ToString_UsesUpperPrefixAndPaddedNumber()
    {
        Assert.Equal("AB-0012", new ProductCode("ab", 12).ToString());
        Assert.Equal("X-12345", new ProductCode("x", 12345).ToString());
    }

    [Fact]
    public void Distinct_KeepsFirstOccurrenceOrder()
    {
        var result = ProductCode.Distinct(
        [
            new ProductCode("b", 1),
            new ProductCode("a", 2),
            new ProductCode("B", 1),
            new ProductCode("A", 2),
            new ProductCode("c", 3),
        ]);

        Assert.Equal(["B-0001", "A-0002", "C-0003"], result.Select(c => c.ToString()));
        Assert.Equal("b", result[0].Prefix);
    }
}
