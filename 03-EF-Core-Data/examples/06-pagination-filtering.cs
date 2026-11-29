// Example 06 — Pagination and filtering.
// Never return a list without a page size cap and a stable order.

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

public record PagedResult<T>(List<T> Items, int TotalCount, int Page, int PageSize);

public static class PaginationExamples
{
    public static async Task<PagedResult<ProductDto>> GetProductsAsync(
        StoreDbContext db, string? search, int? categoryId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);

        // Build the query step by step. Nothing runs until ToListAsync.
        var query = db.Products.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            // Lowercase both sides: Contains is case-sensitive on SQLite,
            // so searching "phone" would miss "Phone Stand" without this.
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(p => p.Name.ToLower().Contains(term));
        }

        if (categoryId is not null)
        {
            query = query.Where(p => p.CategoryId == categoryId);
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderBy(p => p.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new ProductDto(p.Id, p.Name, p.Price, p.Category!.Name))
            .ToListAsync();

        return new PagedResult<ProductDto>(items, totalCount, page, pageSize);
    }
}
