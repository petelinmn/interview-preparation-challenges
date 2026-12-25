using Shop.BuildingBlocks;

namespace Shop.UnitTests.BuildingBlocks;

public class MoneyTests
{
    [Theory]
    [InlineData(19.99, 1999)]
    [InlineData(0.01, 1)]
    [InlineData(100, 10000)]
    [InlineData(0, 0)]
    public void ToCents(double amount, long cents) => Assert.Equal(cents, Money.ToCents((decimal)amount));

    [Fact]
    public void ToCents_MoreThanTwoDecimals_Throws() => Assert.Throws<ArgumentException>(() => Money.ToCents(1.001m));

    [Theory]
    [InlineData(1999, 19.99)]
    [InlineData(5, 0.05)]
    public void FromCents(long cents, double amount) => Assert.Equal((decimal)amount, Money.FromCents(cents));

    [Fact]
    public void RoundTrip_HasNoFloatingPointError()
    {
        for (long cents = 0; cents < 100_000; cents += 7)
            Assert.Equal(cents, Money.ToCents(Money.FromCents(cents)));
    }

    [Fact]
    public void DoubleWouldFail_ButCentsDoNot()
    {
        // 0.1 + 0.2 != 0.3 в double, а в копейках 10 + 20 == 30.
        Assert.NotEqual(0.3, 0.1 + 0.2);
        Assert.Equal(Money.ToCents(0.3m), Money.ToCents(0.1m) + Money.ToCents(0.2m));
    }
}
