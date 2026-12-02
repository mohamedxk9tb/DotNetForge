// Example 02 — EF Core setup and migrations (SQLite)
// SNIPPET, not a runnable project: copy it into a console project
// to run it. The Design package is what makes `dotnet ef` work:
//   dotnet add package Microsoft.EntityFrameworkCore.Design
// (add PrivateAssets="All" to it in a real project file).
// Commands to run in the terminal (from the project folder):
//   dotnet ef migrations add InitialCreate
//   dotnet ef database update
//   dotnet ef migrations add AddProductStock
//   dotnet ef database update

using Microsoft.EntityFrameworkCore;

public sealed class Product
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public decimal Price { get; set; }
    public int Stock { get; set; }
}

public sealed class Category
{
    public int Id { get; set; }
    public required string Name { get; set; }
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

public static class SetupExample
{
    // Call this from Program.cs to register the context.
    // builder.Services.AddDbContext<StoreDbContext>(options =>
    //     options.UseSqlite("Data Source=store.db"));
    public static async Task RunAsync(StoreDbContext db)
    {
        // Apply any pending migrations when the app starts (dev only).
        // In production, apply migrations in the deploy step instead.
        await db.Database.MigrateAsync();

        var product = new Product { Name = "Keyboard", Price = 49.99m, Stock = 10 };
        db.Products.Add(product);
        await db.SaveChangesAsync();

        var count = await db.Products.CountAsync();
        Console.WriteLine($"Products in database: {count}");
    }
}
