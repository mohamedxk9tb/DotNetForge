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
            // LIKE is case-insensitive on SQLite. But my term starts
            // with %, so this search scans the table: the NOCASE index
            // on Product.Name only helps a prefix search (term%), not
            // a %term% search. I keep the % on both sides on purpose:
            // "phone" must still match "iPhone". At real size I need
            // full-text search (see note 06). I never call ToLower()
            // on the column: it would stop the index from being used
            // where it could help.
            var term = $"%{search.Trim()}%";
            query = query.Where(p => EF.Functions.Like(p.Name, term));
        }

        if (categoryId is not null)
        {
            query = query.Where(p => p.CategoryId == categoryId);
        }

        var totalCount = await query.CountAsync();

        // I compute the offset in long: (page - 1) * pageSize passes
        // int.MaxValue for a huge page, and a wrapped-around negative
        // offset would silently return page 1's rows again. Past the
        // last row, I return an empty page with the requested page
        // number, not page 1's rows.
        var offset = (long)(page - 1) * pageSize;

        var items = offset >= totalCount
            ? new List<ProductDto>()
            : await query
                .OrderBy(p => p.Id)
                .Skip((int)offset)
                .Take(pageSize)
                .Select(p => new ProductDto(p.Id, p.Name, p.Price, p.Category!.Name))
                .ToListAsync();

        return new PagedResult<ProductDto>(items, totalCount, page, pageSize);
    }
}
