# Level 3 Exam — Solutions

## Q1. Answer: B

One query loads the list, then one extra query runs for each row when the code runs a separate query per row inside the loop. With 30 rows in 30 different categories, that is 31 queries — the count holds only when each row has a different category and no category is tracked yet; see Q5. Reading an unloaded navigation property is not N+1 in this repo — without lazy loading it throws a `NullReferenceException`; see Q5. An index problem (A) is slow for a different reason, and a migration (C) or a double save (D) is not N+1.

## Q2. Answer: A

The migration works. When I add a new non-nullable property, EF Core generates `AddColumn(..., nullable: false, defaultValue: <CLR default>)`, so the migration succeeds and fills the old rows with the CLR default — `0` for a number, `""` for a string. I can see it in this repo: the store-api migration `20260102000000_AddOrderPriceSnapshotAndConstraints` adds `UnitPrice` with `defaultValue: 0m` and `ProductName` with `defaultValue: ""` to the existing Orders table. The lesson: a CLR default is not always a meaningful value — a price of `0` or an empty name can be wrong for the business — so I read the generated migration and pick a default with meaning. When the CLR default is wrong, I fix it by giving the column a default value, or by adding it as nullable first, filling the old rows, and then making it non-nullable in a second migration.

## Q3. Answer: C

`Take(pageSize)` with a cap is the line that limits the result. `OrderBy` only sorts, `AsNoTracking` only stops tracking, and `Include` only loads related data. Without a capped `Take`, a client can ask for the whole table.

## Q4. Answer: B

One `SaveChangesAsync` call wraps both changes in one transaction. They succeed together or fail together. Saving twice (A, C) leaves a middle state: an order with no stock change, or a stock change with no order. Transactions exist for this exact case.

## Q5. Answer: 31 queries — this is N+1

`ToListAsync()` runs 1 query for the 30 products. Then each `FindAsync(p.CategoryId)` in the loop runs 1 more query — but only for a category EF Core has not loaded yet. The 31 total holds because the question states each product has a different category: 1 + 30 = 31. With my real seed data (8 products across 3 categories), the same loop runs only 4 queries — 1 for the products, then 1 per category — because `FindAsync` checks the change tracker first and a category already loaded is never queried again. Fix it with `.Include(p => p.Category)` before `ToListAsync`, or better for a read-only list, with a `Select` into a DTO that reads `p.Category.Name` in the same query. Note what the bug is not: if the loop had read `p.Category!.Name` directly without `Include`, there would be no 31 queries — this repo has no lazy loading, so the unloaded navigation is `null` and that read throws a `NullReferenceException` on the first product. N+1 needs a query per row, like the `FindAsync` here.

## Q6. Answer: a race condition — two orders for one item (overselling)

Both requests can read the stock at the same time, both see 1 item left, both pass the check, and both save. Each one writes stock `0`, so the last writer wins and the final stock is `0`, not `-1` — the stock never goes below zero here. The real harm is overselling: two orders exist for one item. The check in C# and the save are not one atomic step. Fix it with a database-side check: a concurrency token (`RowVersion`), or an update that only succeeds when `Stock >= quantity`, and check how many rows were changed. If zero rows changed, the second buyer loses.

## Q7. Answer: three problems

1. **No `OrderBy`.** Without a stable order, the database can return rows in any order, so pages overlap and rows repeat or disappear.
2. **No validation or cap.** A bad `pageNumber` (0, negative) makes `Skip` throw an `ArgumentOutOfRangeException` instead of returning a page — the request crashes instead of returning rows. A huge `pageSize` can return the whole table. Clamp `page` to at least 1 and `pageSize` to at most 50.
3. **No DTO and no `AsNoTracking`.** The query loads full entities with tracking. For a list, add `AsNoTracking()` and project only the fields the client needs with `Select`. (A missing filter is not a defect on its own — a list with no search box has nothing to filter by.)

## Q8. Answer: `Select` into a DTO

The page only reads. It needs 20 product names and prices plus one category name. `Select` runs one query, returns only those fields, and uses `AsNoTracking`, so it is the lightest option. `Include` would load the full category object and full tracked entities, which costs more for no benefit. Choose `Include` instead when the code will edit the loaded entities and save them, because a DTO cannot be saved back.

## Q9. Answer: use a migration

A migration is a reviewed, versioned record of the change. Every developer and every environment applies the same change in the same order, and the history table proves which migrations ran. Editing by hand has no record: the next developer does not know the change happened, the test database is different from production, and the next deploy can break or undo it. A hand edit can also drop data by accident with no `Down` method to roll back. A migration is read in review, tested on a copy of real data first, and rolled back with `database update <previous>`.

## Q10. Answer: cursor pagination

Use cursor pagination: the client sends the last id (or timestamp) it saw, and the server returns the next 20 rows after it. It stays fast at any depth, because it filters by key instead of skipping 500,000 rows, and new rows do not shift the pages, so the user never sees a duplicate. The cost of the option not chosen: offset pagination is simpler and supports jumping to page 47, which cursor pagination cannot do. For an endless scroll feed, that jump is not needed, so the trade is worth it.

## Q11. Answer: the check and the save are two steps

Both buyers passed the stock check before either one saved, so each read stock 1 and wrote 0 — two orders for one item, and the store oversold. A plain transaction does not fix it, because the check in C# and the save are two separate steps. The fix in the last box of the diagram is a conditional update in the database: `UPDATE ... WHERE Stock >= quantity`. The number of rows changed is the answer: 1 row means that buyer won and the stock went down, 0 rows means the buyer lost and the order must fail with "not enough stock".
