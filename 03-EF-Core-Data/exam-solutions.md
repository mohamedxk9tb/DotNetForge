# Level 3 Exam — Solutions

## Q1. Answer: B

One query loads the list, then one extra query runs for each row when the code runs a separate query per row inside the loop. With 30 rows, that is 31 queries. Reading an unloaded navigation property is not N+1 in this repo — without lazy loading it throws a `NullReferenceException`; see Q5. An index problem (A) is slow for a different reason, and a migration (C) or a double save (D) is not N+1.

## Q2. Answer: C

The migration fails. Old rows have no value for a non-nullable column, and the database refuses to add it. Fix it by giving the column a default value, or by adding it as nullable first, filling the old rows, and then making it non-nullable in a second migration.

## Q3. Answer: C

`Take(pageSize)` with a cap is the line that limits the result. `OrderBy` only sorts, `AsNoTracking` only stops tracking, and `Include` only loads related data. Without a capped `Take`, a client can ask for the whole table.

## Q4. Answer: B

One `SaveChangesAsync` call wraps both changes in one transaction. They succeed together or fail together. Saving twice (A, C) leaves a middle state: an order with no stock change, or a stock change with no order. Transactions exist for this exact case.

## Q5. Answer: 31 queries — this is N+1

`ToListAsync()` runs 1 query for the 30 products. Then each `FindAsync(p.CategoryId)` in the loop runs 1 more query. Total: 1 + 30 = 31. Fix it with `.Include(p => p.Category)` before `ToListAsync`, or better for a read-only list, with a `Select` into a DTO that reads `p.Category.Name` in the same query. Note what the bug is not: if the loop had read `p.Category!.Name` directly without `Include`, there would be no 31 queries — this repo has no lazy loading, so the unloaded navigation is `null` and that read throws a `NullReferenceException` on the first product. N+1 needs a query per row, like the `FindAsync` here.

## Q6. Answer: a race condition — stock can go below zero

Both requests can read the stock at the same time, both see 1 item left, both pass the check, and both save. The result is stock of -1 and two orders for one item. The check in C# and the save are not one atomic step. Fix it with a database-side check: a concurrency token (`RowVersion`), or an update that only succeeds when `Stock >= quantity`, and check how many rows were changed. If zero rows changed, the second buyer loses.

## Q7. Answer: three problems

1. **No `OrderBy`.** Without a stable order, the database can return rows in any order, so pages overlap and rows repeat or disappear.
2. **No validation or cap.** A bad `pageNumber` (0, negative) or a huge `pageSize` from the URL can return the wrong rows or the whole table. Clamp `page` to at least 1 and `pageSize` to at most 50.
3. **No filter and no DTO.** The query loads full entities with tracking. For a list, add `AsNoTracking()` and project only the fields the client needs with `Select`.

## Q8. Answer: `Select` into a DTO

The page only reads. It needs 20 product names and prices plus one category name. `Select` runs one query, returns only those fields, and uses `AsNoTracking`, so it is the lightest option. `Include` would load the full category object and full tracked entities, which costs more for no benefit. Choose `Include` instead when the code will edit the loaded entities and save them, because a DTO cannot be saved back.

## Q9. Answer: use a migration

A migration is a reviewed, versioned record of the change. Every developer and every environment applies the same change in the same order, and the history table proves which migrations ran. Editing by hand has no record: the next developer does not know the change happened, the test database is different from production, and the next deploy can break or undo it. A hand edit can also drop data by accident with no `Down` method to roll back. A migration is read in review, tested on a copy of real data first, and rolled back with `database update <previous>`.

## Q10. Answer: cursor pagination

Use cursor pagination: the client sends the last id (or timestamp) it saw, and the server returns the next 20 rows after it. It stays fast at any depth, because it filters by key instead of skipping 500,000 rows, and new rows do not shift the pages, so the user never sees a duplicate. The cost of the option not chosen: offset pagination is simpler and supports jumping to page 47, which cursor pagination cannot do. For an endless scroll feed, that jump is not needed, so the trade is worth it.
