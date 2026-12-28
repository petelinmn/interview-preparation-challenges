namespace WebTasks.Task176_EfQueries;

// ============================================================================
// Задача 176: EF Core: N+1 и проекции
// ============================================================================
//
//   • SummariesAsync — по каждому покупателю: имя, число заказов, сумма всех
//     позиций (Quantity * Price). Покупатели без заказов тоже входят (0 и 0).
//     Сортировка по имени. ОДИН запрос к базе, сколько бы ни было покупателей.
//   • TopProductsAsync — count самых продаваемых товаров по суммарному
//     количеству, тоже одним запросом, отбор на стороне базы.
// Ничего не должно попасть в ChangeTracker.
// SQLite не умеет Sum по decimal, поэтому цена хранится в копейках (long).
//
// Проверка:  dotnet test tests/WebTasks.Tests --filter "FullyQualifiedName~Task176_"
// ============================================================================

public sealed class Customer
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public List<Order> Orders { get; set; } = [];
}

public sealed class Order
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public List<OrderLine> Lines { get; set; } = [];
}

public sealed class OrderLine
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public required string Product { get; set; }
    public int Quantity { get; set; }
    public long PriceCents { get; set; }
}

public sealed class ShopContext(DbContextOptions<ShopContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> Lines => Set<OrderLine>();
}

public sealed record CustomerSummary(string Name, int Orders, long TotalCents);

public sealed class OrderQueries(ShopContext context)
{
    public Task<List<CustomerSummary>> SummariesAsync() => throw new NotImplementedException();

    public Task<List<string>> TopProductsAsync(int count) => throw new NotImplementedException();
}
