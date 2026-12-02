// Example 04 — Good queries and the N+1 problem.
// SNIPPET, not a runnable project: copy it into a console project
// with a DbContext to run it.
// A list page must run a fixed number of queries, no matter how many rows it shows.

using Microsoft.EntityFrameworkCore;

public sealed class Category
{
    public int Id { get; set; }
    public required string Name { get; set; }
}

public sealed class Product
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public decimal Price { get; set; }
    public int CategoryId { get; set; }
    public Category? Category { get; set; }
}

public sealed class StoreDbContext : DbContext
{
    public StoreDbContext(DbContextOptions<StoreDbContext> options)
        : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Category> Categories => Set<Category>();
}

public record ProductDto(int Id, string Name, decimal Price, string CategoryName);

public static class GoodQueryExamples
{
    public static async Task BadAsync(StoreDbContext db)
    {
        // BAD: N+1. One query for products, then one query per product.
        // 50 products = 1 + 50 = 51 queries.
        var products = await db.Products.ToListAsync();
        foreach (var p in products)
        {
            var category = await db.Categories.FindAsync(p.CategoryId);
            Console.WriteLine(category!.Name);
        }
        // Note: reading p.Category!.Name here instead would NOT run a query.
        // This repo has no lazy loading, so the unloaded navigation is null
        // and that read throws a NullReferenceException. Real N+1 needs a
        // query per row, like the FindAsync above, or lazy loading turned on.
    }

    public static async Task GoodWithIncludeAsync(StoreDbContext db)
    {
        // GOOD: one query with a JOIN. Use this when you will edit the entities.
        var products = await db.Products
            .Include(p => p.Category)
            .ToListAsync();

        foreach (var p in products)
        {
            Console.WriteLine($"{p.Name} - {p.Category?.Name}");
        }
    }

    public static async Task BestForReadOnlyListAsync(StoreDbContext db)
    {
        // BEST for a read-only list: one query, only the fields you need.
        var list = await db.Products
            .AsNoTracking()
            .Select(p => new ProductDto(p.Id, p.Name, p.Price, p.Category!.Name))
            .ToListAsync();

        foreach (var item in list)
        {
            Console.WriteLine($"{item.Name} - {item.CategoryName}");
        }
    }
}
