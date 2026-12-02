# Medium Problems — Level 3

Solve each problem with EF Core and a small amount of code. Use the hints if you get stuck. Do not look for a full solution.

## 1. The Midnight Sale

**Story:** At midnight, a sale starts and 500 users open the store page at once. The page lists 50 products with their category names. The page code loads the products, then runs one extra query per product inside the loop to get its category (one `FindAsync` per product). With 5 test products the page was fast. With 500 users and 50 products it times out, and the database log shows hundreds of identical queries.

**Goal:** Find the N+1 problem, fix it, and prove the fix by counting the queries before and after. Before the fix, 50 products mean 1 + 50 = 51 queries; after the fix, the same page runs 1 query.

**Hints:**
- Turn on query logging and count the queries for one page load.
- The same `SELECT` repeated with a different id is the clue.
- The queries in the log come from a query per row inside the loop. Just reading `p.Category.Name` without `Include` would not produce them: with no lazy loading in this repo, that navigation is `null` and the read throws a `NullReferenceException` instead of querying.
- Fix it with `Include` first, then try `Select` into a DTO and compare.
- A read-only list should also use `AsNoTracking()`.

## 2. The Last Item, Twice

**Story:** A popular product has 1 item left. Two customers click "Buy" at the exact same second. Both orders succeed. The stock ends at 0, but two orders exist for one item, and the store must call one customer to cancel.

**Goal:** Make the buy action safe when two requests run at the same time, so only one of them succeeds.

**Hints:**
- A check in C# and a save are two separate steps. Another request can slip between them.
- The fix must run in the database, not in your code.
- A `RowVersion` is a `byte[]` column the database changes on every update — EF Core checks it on save and throws if another request changed the row first. Look up a concurrency token (`RowVersion`) or a conditional update that only succeeds when `Stock >= quantity`.
- Check how many rows the update changed. Zero rows means the second buyer lost.

## 3. The Broken Deploy

**Story:** A developer adds a `Discount` column to the `Product` model and deploys on Friday. The app crashes, because the production database has no such column. The developer then adds the column by hand in production, and on Monday the test database breaks, because it never got the change.

**Goal:** Fix the process so this cannot happen again: the change must reach every database in the same way, with a way to roll back.

**Hints:**
- The change belongs in a migration, not in a hand edit.
- Read the migration file before you apply it.
- Apply it to a copy of real data first, not to an empty database.
- A new non-nullable column on a table with rows needs a default value or a two-step change.

## 4. The Page That Shifts

**Story:** A user scrolls through the product list. Page 2 shows a product they already saw on page 1, and another product never appears at all. Meanwhile, new products are added to the store every few minutes.

**Goal:** Explain why the pages shift, fix the paging so the same page always shows the same rows, and say when you would switch to cursor pagination.

**Hints:**
- A query with no `OrderBy` has no stable order.
- New rows added between page requests can shift offset pages.
- A stable sort key, such as `Id`, fixes the random order, but not the shift from new rows.
- Cursor pagination uses the last seen id instead of a page number.

## 5. The Half Order

**Story:** An order endpoint does three things: it creates the order, reduces the stock, and writes a log row. One day the log write fails, and the customer gets an error — but the order and the stock change are already saved. Support now has an order the customer thinks failed.

**Goal:** Redesign the endpoint so the three writes are one atomic action, and write down what happens to the database when each step fails.

**Hints:**
- Three separate `SaveChangesAsync` calls are three separate transactions.
- One `SaveChangesAsync` call is one transaction by itself.
- If you truly need more than one save, wrap them in an explicit transaction with commit and rollback.
- Never call an external service, such as a payment API, inside the transaction.
- Test the failure: make the third step fail on purpose and check that the first two changes are gone.
