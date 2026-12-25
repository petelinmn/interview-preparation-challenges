using Microsoft.EntityFrameworkCore;
using Shop.BuildingBlocks.Messaging;
using Shop.Catalog.Domain;

namespace Shop.Catalog.Data;

public sealed class CatalogDb(DbContextOptions<CatalogDb> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<StockReservation> Reservations => Set<StockReservation>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.ApplyOutboxInbox();
        b.Entity<Product>(e =>
        {
            e.ToTable("products");
            e.HasKey(x => x.Id);
            e.Property(x => x.Sku).HasMaxLength(64).IsRequired();
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.HasIndex(x => x.Sku).IsUnique();
            e.Ignore(x => x.Available);
            e.ToTable(t => t.HasCheckConstraint("ck_stock_nonneg", "\"Stock\" >= 0 AND \"Reserved\" >= 0 AND \"Reserved\" <= \"Stock\""));
        });
        b.Entity<StockReservation>(e =>
        {
            e.ToTable("stock_reservations");
            e.HasKey(x => new { x.OrderId, x.ProductId });
        });
    }
}
