// Example 05 — Transactions: an order and a stock change are one action.
// SNIPPET, not a runnable project: copy it into a console project
// with a DbContext to run it.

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

// Audit log row: written in the same transaction as the order,
// so the log and the order never disagree.
public sealed class AuditLog
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public required string Message { get; set; }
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
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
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
    // in the same unit of work. The second save does real work: it writes
    // an audit log row that needs the order id from the first save.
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
            var order = new Order { ProductId = productId, Quantity = quantity };
            db.Orders.Add(order);
            await db.SaveChangesAsync(); // Save 1: the order now has an id.

            db.AuditLogs.Add(new AuditLog
            {
                OrderId = order.Id,
                Message = $"Order {order.Id} placed for product {productId}."
            });
            await db.SaveChangesAsync(); // Save 2: the log row uses that id.

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    // Race-safe purchase: a conditional update that only succeeds when
    // Stock >= quantity. Two buyers of the last item cannot both pass:
    // the second update changes zero rows. I check the row count.
    public static async Task<bool> TryBuyAsync(StoreDbContext db, int productId, int quantity)
    {
        var affected = await db.Products
            .Where(p => p.Id == productId && p.Stock >= quantity)
            .ExecuteUpdateAsync(p => p.SetProperty(x => x.Stock, x => x.Stock - quantity));

        if (affected == 0)
        {
            return false; // Missing product, or not enough stock.
        }

        db.Orders.Add(new Order { ProductId = productId, Quantity = quantity });
        await db.SaveChangesAsync();
        return true;
    }
}
