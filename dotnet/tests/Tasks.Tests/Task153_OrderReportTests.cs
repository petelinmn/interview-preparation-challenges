using System.Globalization;
using Tasks.CodeReview.Task153_OrderReport;

namespace Tasks.Tests;

public class Task153_OrderReportTests
{
    private static string[] Lines(IEnumerable<Order> orders) => new OrderReport().Build(orders).Split('\n');

    [Fact]
    public void Формат_не_зависит_от_культуры()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("ru-RU");
        try
        {
            Assert.Equal(["Анна;1.50", "Средний чек;1.50"], Lines([new("Анна", 1.5m)]));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Список_вызывающего_не_меняется()
    {
        var orders = new List<Order> { new("A", 1), new("B", 2, Cancelled: true) };

        new OrderReport().Build(orders);

        Assert.Equal(2, orders.Count);
    }

    [Fact]
    public void Источник_перечисляется_один_раз()
    {
        var enumerations = 0;
        IEnumerable<Order> Source()
        {
            enumerations++;
            yield return new Order("A", 1);
        }

        new OrderReport().Build(Source());

        Assert.Equal(1, enumerations);
    }

    [Fact]
    public void Пустой_список()
    {
        var text = new OrderReport().Build([new Order("A", 5, Cancelled: true)]);

        Assert.EndsWith("Средний чек;0.00", text.Replace(',', '.'));
    }

    [Fact]
    public void Равные_суммы_сортируются_по_имени()
    {
        var lines = Lines([new("Борис", 10), new("Анна", 10)]);

        Assert.StartsWith("Анна;", lines[0]);
    }
}
