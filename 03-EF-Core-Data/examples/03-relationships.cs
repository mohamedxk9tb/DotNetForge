// Example 03 — Relationships: one category has many products.
// SNIPPET, not a runnable project: copy it into a console project
// with a DbContext to run it.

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

    // Many-to-many: a product has many tags (see ManyToManyAsync).
    public List<Tag> Tags { get; set; } = [];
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

        // Many-to-many with no join entity class: EF Core makes the
        // join table for me. I add a ProductTag class only when the
        // link itself carries data.
        modelBuilder.Entity<Product>()
            .HasMany(p => p.Tags)
            .WithMany(t => t.Products);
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

    public static async Task ManyToManyAsync(StoreDbContext db)
    {
        // Many-to-many: a product has many tags, a tag has many
        // products. I use this only when the business is really
        // many-to-many. No join entity class is needed for a plain
        // link; I add one (ProductTag) only when the link itself
        // carries data, such as when the tag was added.
        var tag = new Tag { Name = "Sale" };
        var product = await db.Products.FirstAsync();
        product.Tags.Add(tag);
        await db.SaveChangesAsync();

        var tagged = await db.Products
            .Include(p => p.Tags)
            .Where(p => p.Tags.Any(t => t.Name == "Sale"))
            .ToListAsync();

        foreach (var p in tagged)
        {
            Console.WriteLine($"{p.Name} is on sale.");
        }
    }
}

public sealed class Tag
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public List<Product> Products { get; set; } = [];
}

// Join entity, only when the link carries data:
public sealed class ProductTag
{
    public int ProductId { get; set; }
    public int TagId { get; set; }
    public DateTime AddedAt { get; set; }
}
