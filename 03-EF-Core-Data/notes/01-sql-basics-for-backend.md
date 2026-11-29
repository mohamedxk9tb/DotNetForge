# 01 — SQL Basics for Backend

## The real problem

A store page takes 12 seconds to load. The API code looks fine. The real cause is the database: one query loads the whole `Products` table, then the code filters it in memory. The table has 200,000 rows. The fix is not a faster server. The fix is better SQL. Every backend developer must read SQL, even when EF Core writes most of it. When a query is slow, you open the SQL and read it. If you cannot read SQL, you cannot fix the slow page.

## Options

**Option A: Let EF Core do everything and never learn SQL.** This is fast at first. You write LINQ, and EF Core writes SQL for you. But when a query is slow, you are blind. You cannot see the bad join or the missing filter.

**Option B: Write raw SQL for everything.** This gives full control. You write every query by hand. But it is slow to write, easy to make typos in, and you lose EF Core change tracking and type safety.

**Option C: Learn SQL, write LINQ, and read the SQL EF Core makes.** This is the normal senior path. You use LINQ for daily work, but you know what SQL it should make. When it makes bad SQL, you fix the LINQ or drop to raw SQL for that one query.

## Trade-offs

Option A is simple but risky. You ship fast, then you pay later with slow pages you cannot explain. Option B is powerful but slow. A big app has hundreds of queries, and hand-writing all of them wastes time and adds bugs. Option C costs a little learning time now, but it saves hours later. You get the speed of LINQ and the control of SQL. The cost is that you must practise reading SQL, not just writing C#.

## The senior decision and why

Choose Option C. Learn the six SQL ideas that cover 90 percent of backend work: `SELECT`, `WHERE`, `JOIN`, `GROUP BY`, `ORDER BY`, and `LIMIT`. Read the SQL for every query that touches a list page or a report. If the SQL scans the whole table, fix it before you ship. A senior does not guess about the database. A senior checks.

## Code

```sql
-- Get cheap products, newest first, first 20 only
SELECT Id, Name, Price, Stock
FROM Products
WHERE Price < 100 AND Stock > 0
ORDER BY CreatedAt DESC
LIMIT 20;
```

```sql
-- Get each category with its product count
SELECT c.Name, COUNT(p.Id) AS ProductCount
FROM Categories c
LEFT JOIN Products p ON p.CategoryId = c.Id
GROUP BY c.Name
ORDER BY ProductCount DESC;
```

```csharp
// The same first query in LINQ. EF Core turns it into SQL like the one above.
var cheap = await db.Products
    .Where(p => p.Price < 100 && p.Stock > 0)
    .OrderByDescending(p => p.CreatedAt)
    .Select(p => new { p.Id, p.Name, p.Price, p.Stock })
    .Take(20)
    .ToListAsync();
```

## Line-by-line walkthrough

`SELECT Id, Name, Price, Stock` asks for four columns only, not `SELECT *`. Less data moves from the database, so the query is faster. `FROM Products` names the table. `WHERE Price < 100 AND Stock > 0` filters rows inside the database, before any data reaches your app. This is the key line: filter in SQL, not in C#. `ORDER BY CreatedAt DESC` sorts newest first. `LIMIT 20` takes only 20 rows. Without it, a big table sends everything. In the second query, `LEFT JOIN` keeps categories with zero products. An `INNER JOIN` would hide them. `GROUP BY c.Name` groups rows by category so `COUNT` works per group. In the LINQ code, `Where` becomes the SQL `WHERE`, `OrderByDescending` becomes `ORDER BY ... DESC`, `Select` picks only four columns, and `Take(20)` becomes `LIMIT 20`.

## What can go wrong in production

`SELECT *` on a wide table sends columns you never use, including big text fields. A missing `WHERE` loads a million rows into memory and can crash the API. A missing `LIMIT` on a list page does the same thing, slowly. A `JOIN` without a condition makes a cross join: every row times every row. That can turn 1,000 rows into 1,000,000 rows in one second. Sorting without an index on a big table forces a full sort, and the page times out.

## How to debug it

First, look at the SQL EF Core runs. Turn on logging with `LogTo(Console.WriteLine)` in development, or use `ToQueryString()` on an `IQueryable` to print the SQL without running it. Second, read the SQL. Ask: does it filter early? Does it take only what it needs? Third, run the SQL by hand in a SQLite tool with `EXPLAIN QUERY PLAN` in front of it. If you see `SCAN Products`, the database reads the whole table. That means you need an index or a better filter. Fix the LINQ, print the SQL again, and check that it changed.

## How a senior would review this in a PR

A senior reads the query and asks four questions. Does it filter in the database, not in memory? Does it select only the columns it needs? Is there a `Take` or a page size on every list query? Is there an index for the `WHERE` and `ORDER BY` columns? If the answer to any question is no, the PR gets a comment, not an approval. The senior also checks that the query is tested with more than five rows, because a bad query looks fine on five rows and fails on fifty thousand.

## Common mistakes

- Using `SELECT *` out of habit.
- Loading all rows with `ToListAsync()` and then calling `Where` in C#. The filter must be before `ToListAsync`.
- Forgetting `Take` on a list endpoint.
- Using `INNER JOIN` when you need rows with no match, and losing data silently.
- Sorting by a column with no index on a large table.
- Writing SQL with string concatenation and user input. That is SQL injection. Always use parameters.

---

← Previous: [API Design](../../02-ASPNET-Core/notes/06-api-design.md) | [Next: EF Core Setup and Migrations →](02-ef-core-setup-migrations.md) | [↑ Level contents](../README.md)
