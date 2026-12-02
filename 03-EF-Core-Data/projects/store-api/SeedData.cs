using Microsoft.EntityFrameworkCore;

// Seed data for local development. Runs once, on first start,
// and does nothing when the database already has categories.
public static class SeedData
{
    public static async Task SeedAsync(StoreDbContext db)
    {
        // I check categories too, not only products. The old version
        // checked products only: if the app crashed after saving the
        // categories but before saving the products, the next start
        // saw products missing, seeded the categories again, and made
        // duplicates. Checking both tables closes that gap.
        if (await db.Categories.AnyAsync() || await db.Products.AnyAsync())
        {
            return;
        }

        // One transaction, one save: categories and products are
        // seeded together or not at all. A crash in the middle can
        // never leave categories without products.
        await using var transaction = await db.Database.BeginTransactionAsync();

        var electronics = new Category { Name = "Electronics" };
        var books = new Category { Name = "Books" };
        var home = new Category { Name = "Home" };

        db.Categories.AddRange(electronics, books, home);

        var products = new List<Product>
        {
            new() { Name = "Phone Stand", Price = 19.99m, Stock = 50, Category = electronics },
            new() { Name = "Phone Case", Price = 14.99m, Stock = 120, Category = electronics },
            new() { Name = "Wireless Mouse", Price = 29.99m, Stock = 80, Category = electronics },
            new() { Name = "Keyboard", Price = 49.99m, Stock = 40, Category = electronics },
            new() { Name = "Clean Code", Price = 39.99m, Stock = 25, Category = books },
            new() { Name = "Design Patterns", Price = 44.99m, Stock = 15, Category = books },
            new() { Name = "Desk Lamp", Price = 24.99m, Stock = 60, Category = home },
            new() { Name = "Coffee Mug", Price = 9.99m, Stock = 200, Category = home },
        };

        db.Products.AddRange(products);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
