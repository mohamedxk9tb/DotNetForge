// Example 05 — Transactions: an order and a stock change are one action.

using Microsoft.EntityFrameworkCore;

public sealed class Product
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public int Stock { get; set; }
}

public sealed class Order
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class StoreDbContext : DbContext
{
    public StoreDbContext(DbContextOptions<StoreDbContext> options)
        : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
}

public static class TransactionExamples
{
    // One save: EF Core wraps it in a transaction. Both changes
    // succeed together, or both fail together.
    public static async Task<Order> PlaceOrderAsync(StoreDbContext db, int productId, int quantity)
    {
        var product = await db.Products.FindAsync(productId);
        if (product is null || product.Stock < quantity)
        {
            throw new InvalidOperationException("Not enough stock.");
        }

        product.Stock -= quantity;
        var order = new Order { ProductId = productId, Quantity = quantity };
        db.Orders.Add(order);

        await db.SaveChangesAsync();
        return order;
    }

    // Explicit transaction: use this shape when you must save more than once
    // in the same unit of work. Add the second save before CommitAsync.
    // If any step throws, RollbackAsync undoes everything.
    public static async Task PlaceOrderWithExplicitTransactionAsync(StoreDbContext db, int productId, int quantity)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            var product = await db.Products.FindAsync(productId);
            if (product is null || product.Stock < quantity)
            {
                throw new InvalidOperationException("Not enough stock.");
            }

            product.Stock -= quantity;
            db.Orders.Add(new Order { ProductId = productId, Quantity = quantity });
            await db.SaveChangesAsync();

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}
