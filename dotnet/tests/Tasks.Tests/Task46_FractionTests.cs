using Tasks.Task46_Fraction;

namespace Tasks.Tests;

public class Task46_FractionTests
{
    [Theory]
    [InlineData(2, 4, 1, 2)]
    [InlineData(1, -2, -1, 2)]
    [InlineData(-3, -6, 1, 2)]
    [InlineData(0, 5, 0, 1)]
    [InlineData(0, -5, 0, 1)]
    [InlineData(6, 3, 2, 1)]
    [InlineData(7, 1, 7, 1)]
    public void Constructor_Normalizes(long n, long d, long expectedN, long expectedD)
    {
        var f = new Fraction(n, d);

        Assert.Equal(expectedN, f.Numerator);
        Assert.Equal(expectedD, f.Denominator);
    }

    [Fact]
    public void ZeroDenominator_Throws() => Assert.Throws<ArgumentException>(() => new Fraction(1, 0));

    [Fact]
    public void Default_IsZero()
    {
        var f = default(Fraction);

        Assert.Equal(0, f.Numerator);
        Assert.Equal(1, f.Denominator);
        Assert.Equal(new Fraction(0), f);
        Assert.Equal(new Fraction(1, 2), f + new Fraction(1, 2));
        Assert.Equal("0", f.ToString());
        Assert.Equal(new Fraction[2], new[] { default(Fraction), new Fraction(0, 7) });
    }

    [Fact]
    public void Arithmetic()
    {
        var half = new Fraction(1, 2);
        var third = new Fraction(1, 3);

        Assert.Equal(new Fraction(5, 6), half + third);
        Assert.Equal(new Fraction(1, 6), half - third);
        Assert.Equal(new Fraction(1, 6), half * third);
        Assert.Equal(new Fraction(3, 2), half / third);
        Assert.Equal(new Fraction(-1, 6), third - half);
        Assert.Equal(new Fraction(1), half + half);
    }

    [Fact]
    public void DivideByZeroFraction_Throws() =>
        Assert.Throws<DivideByZeroException>(() => new Fraction(1, 2) / new Fraction(0));

    [Fact]
    public void Equality_ComparesValues()
    {
        Assert.True(new Fraction(1, 2) == new Fraction(2, 4));
        Assert.True(new Fraction(1, 2) != new Fraction(1, 3));
        Assert.True(new Fraction(1, 2).Equals((object)new Fraction(3, 6)));
        Assert.False(new Fraction(1, 2).Equals("1/2"));
        Assert.False(new Fraction(1, 2).Equals(null));
    }

    [Fact]
    public void EqualFractions_HaveEqualHashCodes_AndWorkInHashSet()
    {
        Assert.Equal(new Fraction(1, 2).GetHashCode(), new Fraction(5, 10).GetHashCode());

        var set = new HashSet<Fraction> { new(1, 2), new(2, 4), new(3, 6), new(1, 3) };

        Assert.Equal(2, set.Count);
    }

    [Fact]
    public void Comparison()
    {
        Assert.True(new Fraction(1, 3) < new Fraction(1, 2));
        Assert.True(new Fraction(2, 3) > new Fraction(1, 2));
        Assert.True(new Fraction(1, 2) <= new Fraction(2, 4));
        Assert.True(new Fraction(1, 2) >= new Fraction(2, 4));
        Assert.True(new Fraction(-1, 2) < new Fraction(1, 3));
        Assert.True(new Fraction(-1, 2) < new Fraction(-1, 3));
    }

    [Fact]
    public void Sorting()
    {
        var list = new List<Fraction> { new(3, 4), new(-1, 2), new(1, 3), new(0), new(5, 2) };

        list.Sort();

        Assert.Equal(["-1/2", "0", "1/3", "3/4", "5/2"], list.Select(f => f.ToString()));
    }

    [Theory]
    [InlineData(3, 4, "3/4")]
    [InlineData(-1, 2, "-1/2")]
    [InlineData(1, -2, "-1/2")]
    [InlineData(4, 2, "2")]
    [InlineData(0, 3, "0")]
    [InlineData(-6, 3, "-2")]
    public void ToString_Format(long n, long d, string expected) => Assert.Equal(expected, new Fraction(n, d).ToString());

    [Fact]
    public void ImplicitFromLong()
    {
        Fraction three = 3;

        Assert.Equal(new Fraction(3, 1), three);
        Assert.Equal(new Fraction(7, 2), three + new Fraction(1, 2));
        Assert.Equal(new Fraction(5, 2), new Fraction(1, 2) + 2);
    }
}
