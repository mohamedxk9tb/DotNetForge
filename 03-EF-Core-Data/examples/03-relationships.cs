// Example 03 — Relationships: one category has many products.

using Microsoft.EntityFrameworkCore;

public sealed class Category
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public List<Product> Products { get; set; } = [];
}

public sealed class Product
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public decimal Price { get; set; }

    // Foreign key: every product must belong to a category.
    public int CategoryId { get; set; }

    // Navigation property: filled only when you load it.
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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // One category has many products. Deleting a category with
        // products is blocked, so no product is deleted by accident.
        modelBuilder.Entity<Product>()
            .HasOne(p => p.Category)
            .WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public static class RelationshipExamples
{
    public static async Task RunAsync(StoreDbContext db)
    {
        // Load products with their category in one query.
        var products = await db.Products
            .Include(p => p.Category)
            .ToListAsync();

        foreach (var p in products)
        {
            Console.WriteLine($"{p.Name} - {p.Category?.Name}");
        }

        // Set the relationship by id only, no extra load needed.
        var phone = new Product { Name = "Phone", Price = 299m, CategoryId = 1 };
        db.Products.Add(phone);
        await db.SaveChangesAsync();
    }
}
