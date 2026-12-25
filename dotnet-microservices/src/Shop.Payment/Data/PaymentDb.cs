using Microsoft.EntityFrameworkCore;
using Shop.BuildingBlocks.Messaging;
using Shop.Payment.Domain;

namespace Shop.Payment.Data;

public sealed class PaymentDb(DbContextOptions<PaymentDb> options) : DbContext(options)
{
    public DbSet<PaymentRecord> Payments => Set<PaymentRecord>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.ApplyOutboxInbox();
        b.Entity<PaymentRecord>(e =>
        {
            e.ToTable("payments");
            e.HasKey(x => x.OrderId);   // один платёж на заказ: естественный ключ идемпотентности
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(24);
        });
    }
}
