// Example 01 — SQL basics for backend (EF Core + SQLite)
// SNIPPET, not a runnable project: copy it into a console project
// with a DbContext to run it. Run the LINQ queries below. Each one
// becomes SQL like the comment above it.

using Microsoft.EntityFrameworkCore;

public sealed class Product
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public DateTime CreatedAt { get; set; }
    public int CategoryId { get; set; }
}

public sealed class Category
{
    public int Id { get; set; }
    public required string Name { get; set; }
}

public sealed class ShopContext : DbContext
{
    public ShopContext(DbContextOptions<ShopContext> options) : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Category> Categories => Set<Category>();
}

public static class SqlBasicsExamples
{
    public static async Task RunAsync(ShopContext db)
    {
        // SQL: SELECT Id, Name, Price, Stock FROM Products
        //      WHERE Price < 100 AND Stock > 0
        //      ORDER BY CreatedAt DESC LIMIT 20;
        var cheap = await db.Products
            .Where(p => p.Price < 100 && p.Stock > 0)
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new { p.Id, p.Name, p.Price, p.Stock })
            .Take(20)
            .ToListAsync();

        foreach (var p in cheap)
        {
            Console.WriteLine($"{p.Name} - {p.Price}");
        }

        // SQL: SELECT c.Id, c.Name, COUNT(p.Id) AS ProductCount
        //      FROM Categories c LEFT JOIN Products p ON p.CategoryId = c.Id
        //      GROUP BY c.Id, c.Name ORDER BY ProductCount DESC;
        // I group by Id and Name together: two categories can share a
        // name, and grouping by name alone would merge them.
        // SQL Server says the same thing, except LIMIT becomes TOP and
        // Skip/Take becomes OFFSET ... FETCH NEXT ... ROWS ONLY.
        var counts = await db.Categories
            .Select(c => new
            {
                c.Id,
                c.Name,
                ProductCount = db.Products.Count(p => p.CategoryId == c.Id),
            })
            .OrderByDescending(x => x.ProductCount)
            .ToListAsync();

        foreach (var c in counts)
        {
            Console.WriteLine($"{c.Name}: {c.ProductCount}");
        }

        // Raw SQL for a case LINQ cannot express well. Always use parameters.
        var minPrice = 50m;
        var byPrice = await db.Products
            .FromSqlRaw("SELECT * FROM Products WHERE Price >= {0}", minPrice)
            .ToListAsync();

        Console.WriteLine($"Found {byPrice.Count} products at price {minPrice} or more.");
    }
}
