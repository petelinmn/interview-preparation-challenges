using System.Globalization;
using Tasks.Task33_Records;

namespace Tasks.Tests;

public class Task33_MoneyTests
{
    [Fact]
    public void Currency_IsRequired()
    {
        Assert.Throws<ArgumentException>(() => new Money(1, ""));
        Assert.Throws<ArgumentException>(() => new Money(1, "   "));
        Assert.Throws<ArgumentException>(() => new Money(1, null!));
    }

    [Fact]
    public void Currency_IsNormalized()
    {
        Assert.Equal("USD", new Money(1, " usd ").Currency);
    }

    [Fact]
    public void Equality_ByValue()
    {
        Assert.Equal(new Money(5, "USD"), new Money(5, "usd"));
        Assert.True(new Money(5, "USD") == new Money(5m, "USD"));
        Assert.NotEqual(new Money(5, "USD"), new Money(5, "EUR"));
        Assert.NotEqual(new Money(5, "USD"), new Money(6, "USD"));
    }

    [Fact]
    public void WorksAsDictionaryKey()
    {
        var prices = new Dictionary<Money, string> { [new Money(5, "USD")] = "five" };

        Assert.Equal("five", prices[new Money(5, "usd")]);
    }

    [Fact]
    public void With_CreatesCopy()
    {
        var original = new Money(5, "USD");

        var changed = original with { Amount = 7 };

        Assert.Equal(5, original.Amount);
        Assert.Equal(7, changed.Amount);
        Assert.Equal("USD", changed.Currency);
    }

    [Fact]
    public void Deconstruct()
    {
        var (amount, currency) = new Money(3.5m, "eur");

        Assert.Equal(3.5m, amount);
        Assert.Equal("EUR", currency);
    }

    [Fact]
    public void Add_SameCurrency() =>
        Assert.Equal(new Money(7.5m, "USD"), new Money(5, "USD") + new Money(2.5m, "usd"));

    [Fact]
    public void Add_DifferentCurrencies_Throws() =>
        Assert.Throws<InvalidOperationException>(() => new Money(1, "USD") + new Money(1, "EUR"));

    [Fact]
    public void Zero()
    {
        Assert.Equal(new Money(0, "EUR"), Money.Zero("eur"));
        Assert.Equal(new Money(4, "EUR"), Money.Zero("EUR") + new Money(4, "EUR"));
    }

    [Fact]
    public void ToString_UsesInvariantCulture()
    {
        var saved = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("ru-RU");

            Assert.Equal("12.50 USD", new Money(12.5m, "usd").ToString());
            Assert.Equal("3.00 EUR", new Money(3, "EUR").ToString());
        }
        finally
        {
            CultureInfo.CurrentCulture = saved;
        }
    }
}
