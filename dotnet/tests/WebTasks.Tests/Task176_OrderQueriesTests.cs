using WebTasks.Task176_EfQueries;

namespace WebTasks.Tests;

public class Task176_OrderQueriesTests
{
    private const int TimeoutMs = 10_000;

    private static TestDb<ShopContext> Seed()
    {
        var db = new TestDb<ShopContext>(o => new ShopContext(o));
        using var context = db.Create();
        static OrderLine Line(string product, int quantity) =>
            new() { Product = product, Quantity = quantity, PriceCents = 100 };
        context.Customers.AddRange(
            new Customer { Name = "Борис", Orders = [new() { Lines = [Line("чай", 1), Line("кофе", 5)] }, new() { Lines = [Line("чай", 2)] }] },
            new Customer { Name = "Анна", Orders = [new() { Lines = [Line("сахар", 1)] }] },
            new Customer { Name = "Вера" });
        context.SaveChanges();
        db.Commands.Count = 0;
        return db;
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Сводка_одним_запросом()
    {
        using var db = Seed();
        await using var context = db.Create();

        var result = await new OrderQueries(context).SummariesAsync();

        Assert.Equal([new("Анна", 1, 100), new("Борис", 2, 800), new("Вера", 0, 0)], result);
        Assert.Equal(1, db.Commands.Count);
        Assert.Empty(context.ChangeTracker.Entries());
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Топ_товаров()
    {
        using var db = Seed();
        await using var context = db.Create();

        var result = await new OrderQueries(context).TopProductsAsync(2);

        Assert.Equal(["кофе", "чай"], result);
        Assert.Equal(1, db.Commands.Count);
    }
}
