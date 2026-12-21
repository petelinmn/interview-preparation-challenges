using System.Globalization;
using Tasks.Task43_Formatting;

namespace Tasks.Tests;

public class Task43_ReceiptFormatterTests
{
    // Ожидаемое значение собираем PadLeft/PadRight, а не тем же синтаксисом {x,8}.
    private static string Line(string name, int quantity, string unit, string line) =>
        name.PadRight(10) + " " + quantity.ToString().PadLeft(3) + " x " + unit.PadLeft(7) + " = " + line.PadLeft(8);

    private static string Total(string total) => "TOTAL".PadRight(10) + total.PadLeft(25);

    [Fact]
    public void Format_Receipt()
    {
        var receipt = ReceiptFormatter.Format([
            new ReceiptItem("Tea", 2, 1.5m),
            new ReceiptItem("Cake", 1, 12m),
        ]);

        var expected = string.Join('\n',
            Line("Tea", 2, "1.50", "3.00"),
            Line("Cake", 1, "12.00", "12.00"),
            Total("15.00"));
        Assert.Equal(expected, receipt);
    }

    [Fact]
    public void Format_NoItems_OnlyTotal() =>
        Assert.Equal(Total("0.00"), ReceiptFormatter.Format([]));

    [Fact]
    public void Format_NoTrailingNewline() =>
        Assert.False(ReceiptFormatter.Format([new ReceiptItem("A", 1, 1m)]).EndsWith('\n'));

    [Fact]
    public void Format_LongNameIsNotTruncated()
    {
        var receipt = ReceiptFormatter.Format([new ReceiptItem("Extraordinary", 3, 0.1m)]);

        Assert.Equal(Line("Extraordinary", 3, "0.10", "0.30") + "\n" + Total("0.30"), receipt);
    }

    [Fact]
    public void Format_BigNumbers_KeepTwoDecimals()
    {
        var receipt = ReceiptFormatter.Format([new ReceiptItem("Car", 2, 12345.678m)]);

        Assert.Contains("12345.68", receipt);
        Assert.Contains("24691.36", receipt);
    }

    [Fact]
    public void Format_IgnoresCurrentCulture()
    {
        var saved = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("ru-RU");

            var receipt = ReceiptFormatter.Format([new ReceiptItem("Tea", 2, 1.5m)]);

            Assert.Contains("1.50", receipt);
            Assert.DoesNotContain(',', receipt);
        }
        finally
        {
            CultureInfo.CurrentCulture = saved;
        }
    }

    [Fact]
    public void Format_Null_Throws() =>
        Assert.Throws<ArgumentNullException>(() => ReceiptFormatter.Format(null!));
}
