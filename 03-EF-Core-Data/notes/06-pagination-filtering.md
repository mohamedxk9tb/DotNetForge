# 06 — Pagination and Filtering

## TL;DR

I never return an unbounded list. Every list endpoint takes `page` and `pageSize`, caps `pageSize` at 50, filters in the database, and returns a page with a total count.

## The problem I hit

My store had 100,000 products, and my list endpoint still returned all of them. The response was 40 MB. The mobile app froze, the page timed out, and the database worked hard on every single visit. The fix was not a bigger server. The fix was to return one page at a time, and to let the user filter before the data moves.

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

public record PagedResult<T>(List<T> Items, int TotalCount, int Page, int PageSize);
```

`Math.Clamp(pageSize, 1, 50)` stops a client from asking for 100,000 rows. `OrderBy(p => p.Id)` gives a stable order: without it, pages overlap and rows repeat. `Skip` and `Take` become `LIMIT` and `OFFSET` in SQLite SQL, and `OFFSET` / `FETCH` in SQL Server. Nothing touches the database until `ToListAsync`. The response carries the total count, so the client can show pages and knows when to stop.

💡 **Why this matters:** the filter must run before `Skip` / `Take` and before `ToListAsync`. Filtering after `ToListAsync` loads the whole table first — the same bug as returning everything.

### Offset is fast on shallow pages, slow on deep ones

`Skip(100000)` still reads 100,000 rows to throw them away. So my promise is narrower than "stays fast at 100,000 rows": offset pagination stays fast for admin lists and store pages, where users click next and rarely jump to page 90. For an endless feed that users scroll forever, I switch to cursor pagination: the client sends the last id it saw, and the server returns the next 20 rows after it. Cursor pagination stays fast at any depth and never shifts when new rows are added — but the client cannot jump to page 47.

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

## What can go wrong

- A missing page size cap lets one request load the whole table and take down the API.
- No `OrderBy` means pages shift between requests and users see duplicates.
- A `Contains` search on a big text column with no index is slow; at real size I need a real search index or full-text search.
- Counting the total with `CountAsync` on a huge table adds a second heavy query, so some APIs return `hasMore` instead of a total.
- A bot that walks page by page can hammer the database.

⚠️ **Watch out:** a 10,000-character search term can hurt the database. I trim the term and limit its length before I use it.

## When to use it

| Situation | My choice |
|---|---|
| Admin table, page jumps | Offset pagination (`Skip` / `Take`) + total count |
| Endless scroll feed, huge table | Cursor pagination (last id seen) |
| A million-row table | I think twice before I return a total count on every request |

## Try it

1. I call the endpoint with `page=1&pageSize=5`, then `page=2&pageSize=5`, and check that no id appears on both pages.
2. I print the SQL with `ToQueryString()`: the `WHERE`, the `ORDER BY`, and the `LIMIT` / `OFFSET` must all appear in the SQL.
3. I ask for `pageSize=10000` and check that I get at most 50 rows. I ask for `page=0` and check that I get page 1, not an error.

📌 **Remember:** never return an unbounded list. If my endpoint has no page size, it has a bug.

## Exit checklist

- [ ] Every list endpoint caps the page size and validates the page.
- [ ] My filters run in the database, before `Skip` / `Take`.
- [ ] My order is stable, and my response carries the total count.
- [ ] I know when to switch from offset to cursor pagination.

---

← Previous: [Transactions](05-transactions.md) | [Next: JWT Auth →](../../04-Backend-Skills/notes/01-jwt-auth.md) | [↑ Level contents](../README.md)
