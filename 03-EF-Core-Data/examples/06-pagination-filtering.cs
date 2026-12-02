// Example 06 — Pagination and filtering.
// SNIPPET, not a runnable project: copy it into a console project
// with a DbContext to run it.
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
        // No AsQueryable() call: DbSet already is IQueryable, so the
        // call would change nothing.
        var query = db.Products.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            // LIKE is case-insensitive on SQLite, and the NOCASE index
            // on Product.Name makes the search use that index. I never
            // call ToLower() on the column: it would stop the index
            // from being used and force a full table scan.
            var term = $"%{search.Trim()}%";
            query = query.Where(p => EF.Functions.Like(p.Name, term));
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
