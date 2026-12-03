# 06 — Pagination and Filtering

## TL;DR

I never return an unbounded list. Every list endpoint takes `page` and `pageSize`, caps `pageSize` at 50, filters in the database, and returns a page with a total.

## The problem I hit

My store had 100,000 products, and my list endpoint still returned all of them. The response was 40 MB: the mobile app froze, the page timed out, and the database worked hard on every visit. The fix was not a bigger server — it was one page at a time, with the filter running before the data moves.

## How it works

```csharp
// GET /products?page=2&pageSize=20&search=phone&categoryId=3
public async Task<PagedResult<ProductDto>> GetProductsAsync(
    StoreDbContext db, string? search, int? categoryId, int page, int pageSize)
{
    page = Math.Max(page, 1);
    pageSize = Math.Clamp(pageSize, 1, 50);

    var query = db.Products.AsNoTracking();

    if (!string.IsNullOrWhiteSpace(search))
    {
        // LIKE is case-insensitive on SQLite. But my term starts
        // with %, so this search scans the table: the NOCASE index
        // on Product.Name only helps a prefix search (term%), not
        // a %term% search. I keep the % on both sides on purpose:
        // "phone" must still match "iPhone". At real size I need
        // full-text search (see below). I never call ToLower() on
        // the column: it would stop the index from being used
        // where it could help.
        var clean = search.Trim();
        if (clean.Length > 100) clean = clean[..100];
        var term = $"%{clean}%";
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

public record PagedResult<T>(List<T> Items, int TotalCount, int Page, int PageSize);
```

`Math.Clamp(pageSize, 1, 50)` stops a client from asking for 100,000 rows. `OrderBy(p => p.Id)` gives a stable order: without it, pages overlap and rows repeat. `Skip` and `Take` become `LIMIT` and `OFFSET` in SQLite, and `OFFSET` / `FETCH` in SQL Server. Nothing materializes the page until `ToListAsync` — but `CountAsync` runs its own query first, so the page costs two queries: the count, then the rows. The response carries the total count, so the client can show pages and know when to stop. I compute the offset in `long`: for a huge page, `(page - 1) * pageSize` passes `int.MaxValue` and wraps around, so past the last row I return an empty page instead of page 1's rows.

> 💡 **Why this matters:** the filter must run before `Skip` / `Take` and before `ToListAsync` — filtering after loads the whole table first, the same bug as returning everything.

### Offset is fast on shallow pages, slow on deep ones

`Skip(100000)` still reads 100,000 rows to throw them away. So my promise is narrower than "stays fast at 100,000 rows": offset pagination stays fast for admin lists and store pages, where users click next and rarely jump to page 90. For an endless feed, I switch to cursor pagination: the client sends the last id it saw, and the server returns the next 20 rows after it. Cursor pagination stays fast at any depth and never shifts as rows are added — but the client cannot jump to page 47.

```csharp
// Cursor pagination: no Skip, no deep-page slowdown.
public async Task<List<ProductDto>> GetNextPageAsync(
    StoreDbContext db, int lastIdSeen, int pageSize = 20)
{
    return await db.Products
        .AsNoTracking()
        .Where(p => p.Id > lastIdSeen)
        .OrderBy(p => p.Id)
        .Take(pageSize)
        .Select(p => new ProductDto(p.Id, p.Name, p.Price, p.Category!.Name))
        .ToListAsync();
}
```

### At real size, I switch `%term%` to full-text search

The `%term%` search above scans the whole table: no plain index can help a term that starts with `%`. On SQLite I reach for FTS5 — a virtual table that indexes the words in `Name`, not the rows. This is a sketch, not the full setup: I fill the table once from `Products`, and I rebuild it when products change.

```csharp
// One-time setup: a virtual table that indexes the words in Name.
db.Database.ExecuteSqlRaw("CREATE VIRTUAL TABLE ProductSearch USING fts5(Name)");
db.Database.ExecuteSqlRaw("INSERT INTO ProductSearch(Name) SELECT Name FROM Products");

// Search: MATCH uses the word index instead of scanning the table.
// I clean the term first: MATCH has its own special characters,
// and a raw user term can break the query.
var names = await db.Database
    .SqlQueryRaw<string>(
        "SELECT Name FROM ProductSearch WHERE ProductSearch MATCH {0}", clean)
    .ToListAsync();
query = query.Where(p => names.Contains(p.Name));
```

I keep the `%term%` LIKE search while the table is small, and I move to FTS5 when the scan starts to hurt.

## What can go wrong

- No page size cap lets one request load the whole table and take down the API.
- No `OrderBy` means pages shift and users see duplicates.
- A `Contains` search on a big text column with no index is slow; at real size I need full-text search.
- Counting the total with `CountAsync` on a huge table adds a second heavy query, so some APIs return `hasMore` instead.
- A bot walking page by page can hammer the database.

> ⚠️ **Watch out:** a 10,000-character search term can hurt the database — I trim the term and limit its length first.

## When to use it

| Situation | My choice |
|---|---|
| Admin table, page jumps | Offset pagination (`Skip` / `Take`) + total count |
| Endless scroll feed, huge table | Cursor pagination (last id seen) |
| A million-row table | I think twice before returning a total count on every request |

## Try it

1. I call the endpoint with `page=1&pageSize=5`, then `page=2&pageSize=5`, and check no id appears on both pages.
2. I print the SQL with `ToQueryString()`: the `WHERE`, `ORDER BY`, and `LIMIT` / `OFFSET` must all appear.
3. I ask for `pageSize=10000` and check I get at most 50 rows. I ask for `page=0` and check I get page 1, not an error.

> 📌 **Remember:** never return an unbounded list. If my endpoint has no page size, it has a bug.

## Exit checklist

- [ ] Every list endpoint caps the page size and validates the page.
- [ ] My filters run in the database, before `Skip` / `Take`.
- [ ] My order is stable, and my response carries the total.
- [ ] I know when to switch from offset to cursor pagination.

---

← Previous: [Transactions](05-transactions.md) | [Next: JWT Auth →](../../04-Backend-Skills/notes/01-jwt-auth.md) | [↑ Level contents](../README.md)

Task: [task6.md](../tasks/task6.md) | Example: [06-pagination-filtering.cs](../examples/06-pagination-filtering.cs)
