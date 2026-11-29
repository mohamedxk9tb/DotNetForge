# 06 — Pagination and Filtering

## The real problem

The store now has 100,000 products. The list endpoint still returns all of them. The response is 40 MB. The mobile app freezes, the page times out, and the database works hard on every single visit. The fix is not a bigger server. The fix is to return one page at a time, and to let the user filter before the data moves. Pagination and filtering are not nice extras. They are what make a list endpoint work at real size. Every list a user can scroll must be paged. Every list a user can search must be filtered in the database.

## Options

**Option A: Return everything and let the client page it.** The API sends all rows, and the frontend shows 20 at a time. This is easy to write and it dies fast. The first page costs the same as the whole table. Never do this.

**Option B: Offset pagination with `Skip` and `Take`.** Page 1 takes rows 0 to 19, page 2 skips 20 and takes 20, and so on. This is simple, it works with page numbers in a URL, and it is the right choice for most admin lists and store pages.

**Option C: Cursor pagination with a key, usually the id or a timestamp.** The client sends the last id it saw, and the server returns the next 20 rows after it. This is faster on huge tables and stable when new rows are added, because a new row does not shift the pages. It is more work to build, and the client cannot jump to page 47.

## Trade-offs

Option A costs nothing to write and everything to run. Option B is easy to understand and to test, but deep pages get slow: `Skip(100000)` still reads 100,000 rows to throw them away. It also shifts when rows are added between requests, so a user can see the same row twice or miss a row. Option C is fast at any depth and stable, but you lose random page jumps, and sorting must use a unique key or the cursor breaks. For a store front page, where users click next and rarely jump to page 90, cursor pagination is better. For an admin table where users jump to a page number, offset is fine and simpler.

## The senior decision and why

Use Option B, offset pagination, for this level, with a fixed maximum page size and filtering in the database. Use cursor pagination later, when a list is huge and users scroll without jumping. The senior rule is: never return an unbounded list. Every list endpoint takes `page` and `pageSize`, caps `pageSize` at 50, validates both, filters with `Where` before `Skip`, and returns the total count so the client can show pages.

## Code

```csharp
// GET /products?page=2&pageSize=20&search=phone&categoryId=3
public async Task<List<ProductDto>> GetProductsAsync(
    StoreDbContext db, string? search, int? categoryId, int page, int pageSize)
{
    page = Math.Max(page, 1);
    pageSize = Math.Clamp(pageSize, 1, 50);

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

    return await query
        .OrderBy(p => p.Id)
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .Select(p => new ProductDto(p.Id, p.Name, p.Price, p.Category!.Name))
        .ToListAsync();
}
```

## Line-by-line walkthrough

`page = Math.Max(page, 1)` stops page 0 or negative pages. `Math.Clamp(pageSize, 1, 50)` stops a client from asking for 100,000 rows by sending `pageSize=100000`. The query starts as `AsNoTracking().AsQueryable()`, so filters can be added step by step without running anything yet. Nothing touches the database until `ToListAsync`. The `search` filter lowercases both sides before `Contains`, because `Contains` is case-sensitive on SQLite: without it, searching `phone` misses `Phone Stand`. It runs in the database, not in memory. The `categoryId` filter adds a second `WHERE` condition. `OrderBy(p => p.Id)` gives a stable order: without it, the database can return rows in any order, and pages will overlap. `Skip((page - 1) * pageSize)` skips the rows of earlier pages. `Take(pageSize)` takes only this page. `Select` projects four fields into a DTO, so the query stays light.

## What can go wrong in production

A missing page size cap lets one request load the whole table and take down the API. No `OrderBy` means pages shift between requests and users see duplicates. Filtering after `ToListAsync` loads the table first and filters in memory, which is the same bug as returning everything. A `Contains` search on a big text column with no index is slow; at real size you need a real search index or a full-text search. Deep offset pages get slow, and a bot that walks page by page can hammer the database. Returning the total count with `CountAsync` on a huge table adds a second heavy query, so some APIs return `hasMore` instead of a total.

## How to debug it

Call the endpoint with `page=1&pageSize=5`, then `page=2&pageSize=5`, and check that no id appears on both pages. If it does, the order is not stable. Check the SQL with `ToQueryString()`: the `WHERE` filters must appear in the SQL, and `Skip` and `Take` must appear as `LIMIT` and `OFFSET`. If the filter is missing from the SQL, it runs in memory. Test the cap: ask for `pageSize=10000` and check that you get at most 50 rows. Test page 0 and page -1 and check that you get page 1, not an error. If page 200 is slow, log the query time and consider a cursor, or an index on the sort column.

## How a senior would review this in a PR

A senior checks the list endpoint like a gate. Is there a page size cap? Is the page validated? Is the filter in the database? Is there a stable `OrderBy`? Does the response include a total count or a `hasMore` flag, so the client knows when to stop? Is the search term trimmed and limited in length, so a 10,000-character search cannot hurt the database? If the endpoint returns entities instead of DTOs, that is a comment. If the count query runs on every request for a million-row table, the senior asks whether the total is worth the cost.

## Common mistakes

- Returning all rows and paging on the client.
- Forgetting the page size cap.
- Forgetting `OrderBy`, so pages overlap and rows repeat.
- Filtering after `ToListAsync` instead of before it.
- Using `Skip` on a deep page for a feed that users scroll forever.
- Trusting `page` and `pageSize` from the URL without validation.
- Counting the total on every request for a huge table, and doubling the query cost.

---

← Previous: [Transactions](05-transactions.md) | [Next: JWT Auth →](../../04-Backend-Skills/notes/01-jwt-auth.md) | [↑ Level contents](../README.md)
