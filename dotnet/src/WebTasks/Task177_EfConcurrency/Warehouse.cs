namespace WebTasks.Task177_EfConcurrency;

// ============================================================================
// Задача 177: EF Core: оптимистичная конкуренция
// ============================================================================
//
// ReserveAsync(productId, quantity) уменьшает остаток. Вызовы идут параллельно,
// каждый со своим DbContext (фабрика передаётся в конструктор).
//   • Не хватает товара или товара нет -> false.
//   • quantity <= 0 -> ArgumentOutOfRangeException.
//   • Остаток не уходит в минус, обновления не теряются.
//   • При конфликте версии перечитай и попробуй снова, не больше MaxAttempts
//     раз; после этого пробрось DbUpdateConcurrencyException.
// Допиши модель так, чтобы EF замечал конфликт (Version уже есть в сущности).
//
// Проверка:  dotnet test tests/WebTasks.Tests --filter "FullyQualifiedName~Task177_"
// ============================================================================

public sealed class Stock
{
    public int Id { get; set; }
    public int Quantity { get; set; }
    public int Version { get; set; }
}

public sealed class StockContext(DbContextOptions<StockContext> options) : DbContext(options)
{
    public DbSet<Stock> Stocks => Set<Stock>();

    // Настрой токен конкуренции в OnModelCreating.
}

public sealed class Warehouse(Func<StockContext> createContext)
{
    public const int MaxAttempts = 5;

    public Task<bool> ReserveAsync(int productId, int quantity) => throw new NotImplementedException();
}
