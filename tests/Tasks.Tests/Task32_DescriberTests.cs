using Tasks.Task32_PatternMatching;

namespace Tasks.Tests;

public class Task32_DescriberTests
{
    [Fact]
    public void Describe_Null() => Assert.Equal("nothing", Describer.Describe(null));

    [Theory]
    [InlineData(-5, "negative number")]
    [InlineData(0, "zero")]
    [InlineData(7, "positive number")]
    public void Describe_Int(int value, string expected) => Assert.Equal(expected, Describer.Describe(value));

    [Fact]
    public void Describe_Strings()
    {
        Assert.Equal("empty string", Describer.Describe(""));
        Assert.Equal("string of length 5", Describer.Describe("hello"));
    }

    [Fact]
    public void Describe_Bool()
    {
        Assert.Equal("yes", Describer.Describe(true));
        Assert.Equal("no", Describer.Describe(false));
    }

    [Fact]
    public void Describe_Collections()
    {
        Assert.Equal("empty collection", Describer.Describe(new List<int>()));
        Assert.Equal("collection of 3", Describer.Describe(new[] { 1, 2, 3 }));
        Assert.Equal("collection of 1", Describer.Describe(new Dictionary<string, int> { ["a"] = 1 }));
    }

    [Fact]
    public void Describe_OtherTypes()
    {
        Assert.Equal("Double", Describer.Describe(1.5));
        Assert.Equal("Uri", Describer.Describe(new Uri("http://localhost")));
    }

    [Theory]
    [InlineData("US", 0.5, 5)]
    [InlineData("US", 1.0, 5)]
    [InlineData("CA", 1.01, 10)]
    [InlineData("CA", 5.0, 10)]
    [InlineData("US", 5.01, 20)]
    [InlineData("DE", 0, 7)]
    [InlineData("FR", 3, 14)]
    [InlineData("DE", 100, 28)]
    [InlineData("JP", 0.1, 30)]
    [InlineData("us", 0.1, 30)]
    public void ShippingCost(string country, double weight, int expected) =>
        Assert.Equal(expected, Describer.ShippingCost(weight, country));

    [Fact]
    public void ShippingCost_InvalidArguments()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Describer.ShippingCost(-1, "US"));
        Assert.Throws<ArgumentNullException>(() => Describer.ShippingCost(1, null!));
    }

    [Theory]
    [InlineData(1, "1")]
    [InlineData(3, "Fizz")]
    [InlineData(5, "Buzz")]
    [InlineData(10, "Buzz")]
    [InlineData(15, "FizzBuzz")]
    [InlineData(14, "14")]
    [InlineData(30, "FizzBuzz")]
    public void FizzBuzz(int n, string expected) => Assert.Equal(expected, Describer.FizzBuzz(n));

    [Fact]
    public void FizzBuzz_NonPositive_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Describer.FizzBuzz(0));
}
