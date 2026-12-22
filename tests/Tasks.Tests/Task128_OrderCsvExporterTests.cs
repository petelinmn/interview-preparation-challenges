using System.Globalization;
using System.Runtime.CompilerServices;
using Tasks.InterviewTasks.Task128_CsvExport;

namespace Tasks.Tests;

public class Task128_OrderCsvExporterTests
{
    private const int TimeoutMs = 10_000;
    private const string Header = "Id,CreatedAt,Customer,Total,Comment\r\n";
    private static readonly DateTimeOffset Created = new(2026, 3, 5, 14, 7, 9, TimeSpan.Zero);

    private sealed class ListSource(params OrderRow[] rows) : IOrderSource
    {
        public CancellationToken Token;

        public async IAsyncEnumerable<OrderRow> GetOrders([EnumeratorCancellation] CancellationToken cancellationToken)
        {
            Token = cancellationToken;
            foreach (var row in rows)
            {
                await Task.Yield();
                cancellationToken.ThrowIfCancellationRequested();
                yield return row;
            }
        }
    }

    private static OrderRow Row(string customer = "Ann", string? comment = null, decimal total = 10m, long id = 1) =>
        new(id, Created, customer, total, comment);

    private static async Task<string> Export(params OrderRow[] rows)
    {
        var writer = new StringWriter();
        await new OrderCsvExporter(new ListSource(rows)).ExportAsync(writer);
        return writer.ToString();
    }

    private static async Task<string> SingleLine(OrderRow row)
    {
        var text = await Export(row);
        Assert.StartsWith(Header, text);
        return text[Header.Length..];
    }

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        Assert.Throws<ArgumentNullException>(() => new OrderCsvExporter(null!));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task NullWriter_Throws()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => new OrderCsvExporter(new ListSource()).ExportAsync(null!));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Empty_OnlyHeader_ZeroRows()
    {
        var writer = new StringWriter();
        var count = await new OrderCsvExporter(new ListSource()).ExportAsync(writer);

        Assert.Equal(0, count);
        Assert.Equal(Header, writer.ToString());
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SimpleRows_WithCrlfAndCount()
    {
        var writer = new StringWriter();
        var count = await new OrderCsvExporter(new ListSource(Row(id: 1), Row("Bob", "fast", 1234.5m, id: 2))).ExportAsync(writer);

        Assert.Equal(2, count);
        Assert.Equal(
            Header +
            "1,2026-03-05T14:07:09Z,Ann,10.00,\r\n" +
            "2,2026-03-05T14:07:09Z,Bob,1234.50,fast\r\n",
            writer.ToString());
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Date_IsConvertedToUtc()
    {
        var row = Row() with { CreatedAt = new DateTimeOffset(2026, 3, 5, 17, 7, 9, TimeSpan.FromHours(3)) };
        Assert.StartsWith("1,2026-03-05T14:07:09Z,", await SingleLine(row));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Total_HasTwoDecimals()
    {
        Assert.Contains(",0.10,", await SingleLine(Row(total: 0.1m)));
        Assert.Contains(",1000000.00,", await SingleLine(Row(total: 1_000_000m)));
        Assert.Contains(",-5.25,", await SingleLine(Row(total: -5.25m)));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task IsCultureIndependent()
    {
        var saved = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("ru-RU");
            Assert.Equal("1,2026-03-05T14:07:09Z,Ann,1234.50,\r\n", await SingleLine(Row(total: 1234.5m)));
        }
        finally
        {
            CultureInfo.CurrentCulture = saved;
        }
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData("Smith, John", "\"Smith, John\"")]
    [InlineData("say \"hi\"", "\"say \"\"hi\"\"\"")]
    [InlineData("line1\nline2", "\"line1\nline2\"")]
    [InlineData("a\rb", "\"a\rb\"")]
    [InlineData("plain", "plain")]
    public async Task Customer_IsEscaped(string customer, string expected)
    {
        Assert.Equal($"1,2026-03-05T14:07:09Z,{expected},10.00,\r\n", await SingleLine(Row(customer)));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Comment_IsEscapedToo()
    {
        Assert.EndsWith(",\"a,b\"\r\n", await SingleLine(Row(comment: "a,b")));
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData("=1+1", "'=1+1")]
    [InlineData("+7 999", "'+7 999")]
    [InlineData("-x", "'-x")]
    [InlineData("@SUM(A1)", "'@SUM(A1)")]
    [InlineData("a=b", "a=b")]
    public async Task FormulaInjection_IsNeutralized(string customer, string expected)
    {
        Assert.Equal($"1,2026-03-05T14:07:09Z,{expected},10.00,\r\n", await SingleLine(Row(customer)));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FormulaWithComma_PrefixedThenQuoted()
    {
        var line = await SingleLine(Row("=HYPERLINK(\"http://x\",\"click\")"));
        Assert.Equal("1,2026-03-05T14:07:09Z,\"'=HYPERLINK(\"\"http://x\"\",\"\"click\"\")\",10.00,\r\n", line);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FormulaInComment_IsNeutralized()
    {
        Assert.EndsWith(",'=cmd\r\n", await SingleLine(Row(comment: "=cmd")));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Streams_RowByRow()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var writer = new StringWriter();
        var source = new GatedSource(gate.Task);

        var export = new OrderCsvExporter(source).ExportAsync(writer);

        await Tasks.Tests.Infrastructure.TestWait.Until(() => writer.ToString().Contains("\r\n1,"));
        Assert.False(export.IsCompleted);

        gate.SetResult();
        Assert.Equal(2, await export);
    }

    private sealed class GatedSource(Task gate) : IOrderSource
    {
        public async IAsyncEnumerable<OrderRow> GetOrders([EnumeratorCancellation] CancellationToken cancellationToken)
        {
            yield return Row(id: 1);
            await gate;
            yield return Row(id: 2);
        }
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Token_IsPassedToSource_CancellationPropagates()
    {
        using var cts = new CancellationTokenSource();
        var source = new ListSource(Row(id: 1), Row(id: 2));
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new OrderCsvExporter(source).ExportAsync(new StringWriter(), cts.Token));
    }
}
