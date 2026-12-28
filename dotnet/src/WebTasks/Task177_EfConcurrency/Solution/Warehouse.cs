namespace WebTasks.Task177_EfConcurrency.Solution;

// IsConcurrencyToken добавляет в UPDATE условие WHERE Version = @old. Если строк
// изменено 0, EF бросает DbUpdateConcurrencyException. Версию увеличиваем сами
// (в SQL Server это делает rowversion, в PostgreSQL — xmin).
// Новый контекст на попытку: старый хранит устаревшие значения.
// Для простого декремента лучше один ExecuteUpdateAsync с условием
// Quantity >= n: без чтения и без повторов.

public sealed class Stock
{
    public int Id { get; set; }
    public int Quantity { get; set; }
    public int Version { get; set; }
}

public sealed class StockContext(DbContextOptions<StockContext> options) : DbContext(options)
{
    public DbSet<Stock> Stocks => Set<Stock>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<Stock>().Property(s => s.Version).IsConcurrencyToken();
}

public sealed class Warehouse(Func<StockContext> createContext)
{
    public const int MaxAttempts = 5;

    public async Task<bool> ReserveAsync(int productId, int quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        for (var attempt = 1; ; attempt++)
        {
            await using var context = createContext();
            var stock = await context.Stocks.FindAsync(productId);
            if (stock is null || stock.Quantity < quantity)
                return false;

            stock.Quantity -= quantity;
            stock.Version++;
            try
            {
                await context.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateConcurrencyException) when (attempt < MaxAttempts)
            {
            }
        }
    }
}
