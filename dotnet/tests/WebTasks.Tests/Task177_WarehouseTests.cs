using WebTasks.Task177_EfConcurrency;

namespace WebTasks.Tests;

public class Task177_WarehouseTests
{
    private const int TimeoutMs = 10_000;

    private static TestDb<StockContext> Seed(int quantity)
    {
        var db = new TestDb<StockContext>(o => new StockContext(o));
        using var context = db.Create();
        context.Stocks.Add(new Stock { Id = 1, Quantity = quantity });
        context.SaveChanges();
        return db;
    }

    // Перед сохранением «вмешивается» другой клиент: так конфликт воспроизводится всегда.
    private sealed class Intruder(TestDb<StockContext> db, int times) : Microsoft.EntityFrameworkCore.Diagnostics.SaveChangesInterceptor
    {
        public int Attempts;

        public override async ValueTask<Microsoft.EntityFrameworkCore.Diagnostics.InterceptionResult<int>> SavingChangesAsync(
            Microsoft.EntityFrameworkCore.Diagnostics.DbContextEventData eventData,
            Microsoft.EntityFrameworkCore.Diagnostics.InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (++Attempts <= times)
            {
                await using var other = db.Create();
                await other.Database.ExecuteSqlRawAsync("UPDATE Stocks SET Quantity = Quantity - 1, Version = Version + 1", cancellationToken);
            }

            return result;
        }
    }

    private static Warehouse WithIntruder(TestDb<StockContext> db, Intruder intruder) => new(() =>
    {
        using var original = db.Create();
        var options = new DbContextOptionsBuilder<StockContext>()
            .UseSqlite(original.Database.GetDbConnection())
            .AddInterceptors(intruder)
            .Options;
        return new StockContext(options);
    });

    private static int Quantity(TestDb<StockContext> db)
    {
        using var context = db.Create();
        return context.Stocks.Single().Quantity;
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Обычный_резерв()
    {
        using var db = Seed(10);
        var warehouse = new Warehouse(db.Create);

        Assert.True(await warehouse.ReserveAsync(1, 4));
        Assert.False(await warehouse.ReserveAsync(1, 7));
        Assert.False(await warehouse.ReserveAsync(2, 1));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => warehouse.ReserveAsync(1, 0));
        Assert.Equal(6, Quantity(db));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Конфликт_приводит_к_повтору()
    {
        using var db = Seed(10);

        Assert.True(await WithIntruder(db, new Intruder(db, times: 2)).ReserveAsync(1, 4));

        Assert.Equal(4, Quantity(db));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Число_попыток_ограничено()
    {
        using var db = Seed(100);
        var intruder = new Intruder(db, times: int.MaxValue);

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => WithIntruder(db, intruder).ReserveAsync(1, 1));

        Assert.Equal(Warehouse.MaxAttempts, intruder.Attempts);
    }
}
