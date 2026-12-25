using Microsoft.EntityFrameworkCore;
using Shop.Identity.Domain;

namespace Shop.Identity.Data;

public sealed class IdentityDb(DbContextOptions<IdentityDb> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder b) =>
        b.Entity<User>(e =>
        {
            e.ToTable("users");
            e.HasKey(x => x.Id);
            e.Property(x => x.Email).HasMaxLength(200).IsRequired();
            e.HasIndex(x => x.Email).IsUnique();   // защита от гонки двух регистраций одного email
            e.Ignore(x => x.RoleList);
        });
}
