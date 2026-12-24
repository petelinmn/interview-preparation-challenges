using Tasks.InterviewTasks.Task137_InvoiceCalculator;

namespace Tasks.Tests;

public class Task137_InvoiceCalculatorTests
{
    private static InvoiceLine L(string name, int qty, decimal price, decimal vat) => new(name, qty, price, vat);

    [Fact]
    public void SingleLine_NoDiscount()
    {
        var invoice = InvoiceCalculator.Calculate([L("A", 3, 10m, 0.20m)]);

        Assert.Equal(30m, invoice.Net);
        Assert.Equal(6m, invoice.Vat);
        Assert.Equal(36m, invoice.Gross);
        Assert.Equal(0m, invoice.Discount);
        Assert.Equal([new InvoiceLineTotal("A", 30m)], invoice.Lines);
    }

    [Fact]
    public void DiscountAndTwoVatRates()
    {
        var invoice = InvoiceCalculator.Calculate(
            [L("A", 3, 9.99m, 0.20m), L("B", 1, 100m, 0.10m)], discountPercent: 10m);

        // A: 29.97 -> 26.97 ; B: 100 -> 90
        Assert.Equal([new InvoiceLineTotal("A", 26.97m), new InvoiceLineTotal("B", 90m)], invoice.Lines);
        Assert.Equal(116.97m, invoice.Net);
        Assert.Equal(14.39m, invoice.Vat);  // 5.39 (26.97*0.2) + 9.00
        Assert.Equal(131.36m, invoice.Gross);
        Assert.Equal(13.00m, invoice.Discount);
    }

    [Fact]
    public void Vat_IsRoundedPerRateGroup_NotPerLine()
    {
        var invoice = InvoiceCalculator.Calculate(
            [L("A", 1, 0.25m, 0.10m), L("B", 1, 0.25m, 0.10m), L("C", 1, 0.25m, 0.10m)]);

        Assert.Equal(0.75m, invoice.Net);
        Assert.Equal(0.08m, invoice.Vat);  // по позициям было бы 0.09
        Assert.Equal(0.83m, invoice.Gross);
    }

    [Fact]
    public void Rounding_IsAwayFromZero()
    {
        var invoice = InvoiceCalculator.Calculate([L("A", 1, 0.125m, 0m)]);

        Assert.Equal(0.13m, invoice.Net);   // банковское округление дало бы 0.12
        Assert.Equal(0m, invoice.Vat);
    }

    [Fact]
    public void LineAmount_RoundedBeforeSummation()
    {
        var invoice = InvoiceCalculator.Calculate([L("A", 3, 0.335m, 0m)]);

        Assert.Equal(1.01m, invoice.Net);   // 1.005 -> 1.01
    }

    [Fact]
    public void FullDiscount_ZeroEverything()
    {
        var invoice = InvoiceCalculator.Calculate([L("A", 2, 50m, 0.2m)], 100m);

        Assert.Equal(0m, invoice.Net);
        Assert.Equal(0m, invoice.Vat);
        Assert.Equal(0m, invoice.Gross);
        Assert.Equal(100m, invoice.Discount);
    }

    [Fact]
    public void DiscountSumsToDifference_AfterRounding()
    {
        var invoice = InvoiceCalculator.Calculate(
            [L("A", 1, 0.99m, 0m), L("B", 1, 0.99m, 0m), L("C", 1, 0.99m, 0m)], 33m);

        // каждая: 0.99 * 0.67 = 0.6633 -> 0.66
        Assert.Equal(1.98m, invoice.Net);
        Assert.Equal(0.99m, invoice.Discount);   // 2.97 - 1.98
    }

    [Fact]
    public void KeepsInputOrder_AndDoesNotMutateInput()
    {
        var input = new[] { L("Z", 1, 1m, 0m), L("A", 1, 2m, 0m), L("M", 1, 3m, 0m) };

        var invoice = InvoiceCalculator.Calculate(input, 50m);

        Assert.Equal(["Z", "A", "M"], invoice.Lines.Select(l => l.Description));
        Assert.Equal(1m, input[0].UnitPrice);
    }

    [Fact]
    public void ZeroPriceIsAllowed()
    {
        var invoice = InvoiceCalculator.Calculate([L("Gift", 1, 0m, 0.2m)]);

        Assert.Equal(0m, invoice.Gross);
    }

    [Fact]
    public void Validation()
    {
        Assert.Throws<ArgumentNullException>(() => InvoiceCalculator.Calculate(null!));
        Assert.Throws<ArgumentException>(() => InvoiceCalculator.Calculate([]));
        Assert.Throws<ArgumentOutOfRangeException>(() => InvoiceCalculator.Calculate([L("A", 0, 1m, 0m)]));
        Assert.Throws<ArgumentOutOfRangeException>(() => InvoiceCalculator.Calculate([L("A", 1, -1m, 0m)]));
        Assert.Throws<ArgumentOutOfRangeException>(() => InvoiceCalculator.Calculate([L("A", 1, 1m, 1.5m)]));
        Assert.Throws<ArgumentOutOfRangeException>(() => InvoiceCalculator.Calculate([L("A", 1, 1m, -0.1m)]));
        Assert.Throws<ArgumentOutOfRangeException>(() => InvoiceCalculator.Calculate([L("A", 1, 1m, 0m)], -1m));
        Assert.Throws<ArgumentOutOfRangeException>(() => InvoiceCalculator.Calculate([L("A", 1, 1m, 0m)], 100.5m));
    }
}
