# 04 — Good Queries and the N+1 Problem

## TL;DR

A list endpoint runs a small, fixed number of queries, no matter how many rows it returns. If the query count grows with the row count, my code is wrong.

## The problem I hit

My store page listed 50 products with their category names and took 8 seconds. The code looked clean: load the products, then for each product run one more query to get its category. Behind that loop, EF Core ran 51 queries: one for the products, and one more for each product. That is the N+1 problem. With 500 products it kills the page.

One thing I must not get wrong: reading an unloaded navigation property, like `p.Category.Name` with no `Include`, does not run a query at all. This repo has no lazy loading, so an unloaded navigation is `null` and reading it throws a `NullReferenceException` on the first product. That crash is not N+1. Real N+1 needs a query per row — lazy loading turned on, or a separate query written inside the loop.

## How it works

```csharp
// BAD: N+1. One query for products, then one query per product.
// 50 products = 1 + 50 = 51 queries.
var products = await db.Products.ToListAsync();
foreach (var p in products)
{
    var category = await db.Categories.FindAsync(p.CategoryId);
    Console.WriteLine(category!.Name); // Each FindAsync is a new query.
}
```

```csharp
// GOOD: one query with Include. I use this when I will edit the entities.
var withCategory = await db.Products
    .Include(p => p.Category)
    .ToListAsync();
```

```csharp
// BEST for a read-only list: one query, only the fields I need.
var list = await db.Products
    .AsNoTracking()
    .Select(p => new ProductDto(p.Id, p.Name, p.Price, p.Category!.Name))
    .ToListAsync();

public record ProductDto(int Id, string Name, decimal Price, string CategoryName);
```

In the bad code, `FindAsync` inside the loop runs one extra query per product. In the `Include` version, EF Core adds a `JOIN`, so one query returns products and categories together. In the best version, `AsNoTracking()` tells EF Core not to track the results, because a list page never saves them, and `Select` builds a DTO with four fields only — the SQL selects four columns, not the whole row. Note that `p.Category!.Name` inside the `Select` is safe: EF Core turns it into a SQL `JOIN` and never reads a `null` navigation in C#.

💡 **Why this matters:** N+1 hides on small test data. With 5 products in dev, 6 queries feel instant. With 500 in production, 501 queries time out. I count queries in development, before my users count the seconds.

| Version | Queries for 50 products | When I use it |
|---|---|---|
| Loop with `FindAsync` per row | 51 | Never |
| `Include` | 1 | I will edit the entities |
| `Select` into a DTO | 1 | Read-only list |

## What can go wrong

- `Include` on two collections at once explodes the result into a huge join, with the same row repeated many times.
- `AsNoTracking` on code that later calls `SaveChanges`: the change is silently lost, because nothing is tracked.
- Calling `ToListAsync()` early and then filtering in C# loads the whole table first.
- A `Select` that calls a C# method EF Core cannot translate throws at runtime, on the live site, not at compile time.

⚠️ **Watch out:** a `NullReferenceException` from an unloaded navigation and N+1 look alike, but they are two different bugs. Counting queries finds N+1. It never finds the null read, because no extra query ever runs.

## When to use it

| Situation | My choice |
|---|---|
| Read-only list | `Select` into a DTO + `AsNoTracking()` |
| A page that will edit the data | `Include`, then save the tracked entity |
| A loop that queries per row | Never — I load the related data once |

## Try it

1. Turn on query logging in development and count the queries for one page load.
2. If I see the same `SELECT` repeated with a different id each time, that is N+1. I fix it with `Include` or `Select`, then I count again.
3. I print the SQL with `ToQueryString()` and check for the `JOIN` I expect.

```csharp
// I print the SQL without running the query:
var sql = db.Products.Include(p => p.Category).ToQueryString();
Console.WriteLine(sql);
```

📌 **Remember:** I test list pages with 50 rows, not 5. A bad query looks fine on 5 rows and fails on 500.

## Exit checklist

- [ ] My list endpoints run a fixed number of queries.
- [ ] My read-only lists use `Select` + `AsNoTracking()`.
- [ ] No loop in my code runs a query per row.
- [ ] I can tell N+1 apart from a null navigation read.

---

← Previous: [Relationships](03-relationships.md) | [Next: Transactions →](05-transactions.md) | [↑ Level contents](../README.md)
