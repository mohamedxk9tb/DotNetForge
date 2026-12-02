# Task 6 — Build a Paged, Filtered Product List

Related note: [notes/06-pagination-filtering.md](../notes/06-pagination-filtering.md)

## Goal

Build a product list method with paging, search, and category filtering that stays safe and fast as the table grows.

## Steps

1. Seed 100 products across 4 categories, with names you can search for (for example, 20 names that contain "Phone").
2. Write `GetProductsAsync(db, search, categoryId, page, pageSize)` that returns a page of `ProductDto` items. Validate `page` (minimum 1) and clamp `pageSize` to a maximum of 50.
3. Add the filters before `Skip` / `Take`: `search` filters by name with `Contains`, `categoryId` filters by category. Order by `Id`.
4. Test these calls and record the result count of each: page 1 with size 10; page 2 with size 10 (check no id repeats from page 1); search "Phone" with size 50; a category filter with size 10; `pageSize=10000` (check you get at most 50); `page=0` (check you get page 1).
5. Print the SQL with `ToQueryString()` for the search call. Check that the `WHERE` filter, the `ORDER BY`, and the `LIMIT` / `OFFSET` all appear in the SQL.
6. Add a second method that also returns the total count with `CountAsync()` on the same filtered query. Timing a count on 100 rows means nothing, so seed 10,000 products first (a loop that adds them in batches), then time both methods on 10,000 rows and write down whether the count is worth its cost at that size.

## Acceptance Criteria

- [ ] Page 1 and page 2 return 10 rows each, with no id on both pages.
- [ ] Search returns only products whose name contains the search text.
- [ ] The category filter returns only products in that category.
- [ ] `pageSize=10000` returns at most 50 rows.
- [ ] `page=0` behaves like page 1, with no error.
- [ ] The printed SQL shows the filter, the order, and the limit in the database query.
- [ ] The total-count timing note is written, measured on 10,000 rows, not 100.

## My Review Checklist

- [ ] Is the page size capped, and is the page validated?
- [ ] Does the filter run in the database, before `Skip` / `Take`?
- [ ] Is there a stable `OrderBy`?
- [ ] Does the method return DTOs with `AsNoTracking()`, not tracked entities?
- [ ] Would this endpoint survive a bot asking for page 1 to page 1,000 in a loop?
