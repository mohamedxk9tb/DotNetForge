# 01 — SQL Basics for Backend

## TL;DR

I write LINQ, but I read the SQL it makes. When a list page is slow, the fix is almost always better SQL, not a faster server.

## The problem I hit

I had a store page that took 12 seconds to load. My API code looked fine. The real cause was the database: one query loaded the whole `Products` table, then my code filtered it in memory. The table had 200,000 rows. I learned this rule the hard way: if I cannot read SQL, I cannot fix a slow page.

## How it works

Six ideas cover most of the backend SQL I write: `SELECT`, `WHERE`, `JOIN`, `GROUP BY`, `ORDER BY`, and `LIMIT`.

```sql
-- Cheap products, newest first, first 20 only
SELECT Id, Name, Price, Stock
FROM Products
WHERE Price < 100 AND Stock > 0
ORDER BY CreatedAt DESC
LIMIT 20;
```

```sql
-- Each category with its product count, empty ones included
SELECT c.Id, c.Name, COUNT(p.Id) AS ProductCount
FROM Categories c
LEFT JOIN Products p ON p.CategoryId = c.Id
GROUP BY c.Id, c.Name
ORDER BY ProductCount DESC;
```

Here `db` is the `StoreDbContext` from note 02 — I read the query now and run it after that note. `.Take(20)` keeps the first 20 rows.

```csharp
// The same first query in LINQ. EF Core turns it into SQL like the one above.
var cheap = await db.Products
    .Where(p => p.Price < 100 && p.Stock > 0)
    .OrderByDescending(p => p.CreatedAt)
    .Select(p => new { p.Id, p.Name, p.Price, p.Stock })
    .Take(20)
    .ToListAsync();
```

I filter in the database, not in my code: `WHERE` runs before any row reaches my app. I select only the columns I need, never `SELECT *`. I use `LEFT JOIN` when empty groups must still appear — an `INNER JOIN` would hide them. I group by `Id` and `Name` together: two categories can share a name, and grouping by name alone would merge them into one row.

> 💡 **Why this matters:** one missing `WHERE` can load a million rows into memory and crash my API. The filter line is the most important line in the query.

### SQLite here, SQL Server there

Every example in this level is SQLite dialect. The ideas are the same everywhere, but the words change:

| Idea | SQLite (this level) | SQL Server |
|---|---|---|
| Take 20 rows | `LIMIT 20` | `TOP 20` |
| Skip 20, take 20 | `LIMIT 20 OFFSET 20` | `OFFSET 20 ROWS FETCH NEXT 20 ROWS ONLY` — `ORDER BY` required |
| `Skip` / `Take` in LINQ | becomes `LIMIT` / `OFFSET` | becomes `OFFSET` / `FETCH` |

I write LINQ once, and EF Core translates `Skip` / `Take` to the right dialect. But when I read raw SQL, I must know which dialect I am reading.

## What can go wrong

- `SELECT *` on a wide table sends columns I never use, including big text fields.
- A missing `WHERE` loads a million rows and can crash the API.
- A missing `LIMIT` on a list page does the same thing, slowly.
- A `JOIN` with no condition makes a cross join: 1,000 rows times 1,000 rows.
- Sorting a big table with no index forces a full sort, and the page times out.

> ⚠️ **Watch out:** string concatenation with user input is SQL injection. I always use parameters, never build SQL from user text.

## When to use it

| Situation | My choice |
|---|---|
| Daily queries | LINQ, and I read the SQL it makes |
| A query LINQ cannot say well | Raw SQL with parameters (`FromSqlRaw`) |
| A slow list page | I print the SQL with `ToQueryString()` and read it |
| A report with grouping | SQL `GROUP BY`, or LINQ `GroupBy` |

## Try it

1. Turn on logging in development — `LogTo` goes on the options when I register the context (note 02) — or print one query with `ToQueryString()`.

```csharp
builder.Services.AddDbContext<StoreDbContext>(options =>
    options.UseSqlite("Data Source=store.db")
           .LogTo(Console.WriteLine));
```
2. Run `EXPLAIN QUERY PLAN` before a slow query in DB Browser for SQLite (free, at sqlitebrowser.org). I open my database file with Open Database, pick the Execute SQL tab, and run the query there. If I see `SCAN Products`, the database reads the whole table: I need an index or a better filter.
3. Fix the LINQ, print the SQL again, and check that it changed.

> 📌 **Remember:** filter in SQL, take only what I need, and cap every list. A query that is fast on 5 rows can still fail on 50,000.

## Exit checklist

- [ ] I can read `SELECT`, `WHERE`, `JOIN`, `GROUP BY`, `ORDER BY`, `LIMIT`.
- [ ] My list queries filter in the database and cap the rows.
- [ ] I group by `Id` and `Name`, not by name alone.
- [ ] I know the SQL Server words for `LIMIT` and `OFFSET`.

---

← Previous: [API Design](../../02-ASPNET-Core/notes/06-api-design.md) | [Next: EF Core Setup and the DbContext →](02-ef-core-setup-dbcontext.md) | [↑ Level contents](../README.md)

Task: [task1.md](../tasks/task1.md) | Example: [01-sql-basics-for-backend.cs](../examples/01-sql-basics-for-backend.cs)
