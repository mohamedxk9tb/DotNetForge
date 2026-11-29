using Microsoft.EntityFrameworkCore;

// Seed data for local development. Runs once, on first start,
// and does nothing when the database already has products.
public static class SeedData
{
    public static async Task SeedAsync(StoreDbContext db)
    {
        if (await db.Products.AnyAsync())
        {
            return;
        }

        var electronics = new Category { Name = "Electronics" };
        var books = new Category { Name = "Books" };
        var home = new Category { Name = "Home" };

        db.Categories.AddRange(electronics, books, home);
        await db.SaveChangesAsync();

        var products = new List<Product>
        {
            new() { Name = "Phone Stand", Price = 19.99m, Stock = 50, CategoryId = electronics.Id },
            new() { Name = "Phone Case", Price = 14.99m, Stock = 120, CategoryId = electronics.Id },
            new() { Name = "Wireless Mouse", Price = 29.99m, Stock = 80, CategoryId = electronics.Id },
            new() { Name = "Keyboard", Price = 49.99m, Stock = 40, CategoryId = electronics.Id },
            new() { Name = "Clean Code", Price = 39.99m, Stock = 25, CategoryId = books.Id },
            new() { Name = "Design Patterns", Price = 44.99m, Stock = 15, CategoryId = books.Id },
            new() { Name = "Desk Lamp", Price = 24.99m, Stock = 60, CategoryId = home.Id },
            new() { Name = "Coffee Mug", Price = 9.99m, Stock = 200, CategoryId = home.Id },
        };

        db.Products.AddRange(products);
        await db.SaveChangesAsync();
    }
}
