namespace WebTasks.Task176_EfQueries.Solution;

// Проекция в Select транслируется в SQL целиком: Include не нужен, ленивой
// загрузки и цикла по покупателям нет. Проекции не-сущностей не отслеживаются.
// Include + подсчёт в памяти тоже один запрос, но тянет все строки и размножает
// их в JOIN (при нескольких коллекциях — декартово произведение, AsSplitQuery).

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
    public Task<List<CustomerSummary>> SummariesAsync() =>
        context.Customers
            .OrderBy(c => c.Name)
            .Select(c => new CustomerSummary(
                c.Name,
                c.Orders.Count,
                c.Orders.SelectMany(o => o.Lines).Sum(l => l.Quantity * l.PriceCents)))
            .ToListAsync();

    public Task<List<string>> TopProductsAsync(int count) =>
        context.Lines
            .GroupBy(l => l.Product)
            .OrderByDescending(g => g.Sum(l => l.Quantity))
            .ThenBy(g => g.Key)
            .Select(g => g.Key)
            .Take(count)
            .ToListAsync();
}
