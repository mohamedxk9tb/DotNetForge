// ShopDbContext — the EF Core door to the database.
// The provider is picked in Program.cs from configuration:
//   "sqlite" (default, local file shop.db) or "sqlserver" (docker-compose / Azure).
// One connection string name in the whole track: "ShopDb".
// NOTE: the lines of an order are an owned collection (OwnsMany), so
// they live in their own OrderLine table — keyed by (OrderId, Id) —
// and are deleted with their order (cascade), not in a separate
// aggregate of their own.

using EcommerceApi.Models;
using Microsoft.EntityFrameworkCore;

namespace EcommerceApi.Data;

public sealed class ShopDbContext : DbContext
{
    public ShopDbContext(DbContextOptions<ShopDbContext> options) : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>().OwnsMany(o => o.Lines);
        modelBuilder.Entity<Product>().HasIndex(p => p.Name);
    }
}
