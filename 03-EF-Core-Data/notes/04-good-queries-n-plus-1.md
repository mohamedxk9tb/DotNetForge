# 04 — Good Queries and the N+1 Problem

## The real problem

The store page lists 50 products with their category names. The page takes 8 seconds. The code is short and looks clean: load the products, then for each product run one more query to get its category. But behind that loop, EF Core runs 51 queries: one for the products, and one more for each product's category. That is the N+1 problem. N is the number of products. One plus N queries. With 50 products it is slow. With 500 products it kills the page. The code did not look wrong. The database traffic was wrong, and no one saw it until users complained.

One thing I must not get wrong: reading an unloaded navigation property, like `p.Category.Name` with no `Include`, does not run a query at all. This repo has no lazy loading (no `UseLazyLoadingProxies` anywhere), so an unloaded navigation is `null` and reading it throws a `NullReferenceException` on the first product. Real N+1 needs a query per row — either lazy loading turned on, or, as in the bad code below, a separate query written inside the loop. A `NullReferenceException` and N+1 are two different bugs, and I must not claim both at once.

## Options

**Option A: Load products, then run one extra query per product inside the loop** — for example `FindAsync(p.CategoryId)` for each product. It is easy to write and very easy to ship by accident. It is also the slowest option. Never do this on a list page. Note what Option A is not: just reading `p.Category.Name` without `Include` is not N+1 here — with no lazy loading that navigation is `null`, so the code throws a `NullReferenceException` instead of running any extra query. N+1 happens when each loop step actually queries, whether by lazy loading or by a query written in the loop.

**Option B: Use `Include` to load the category in the same query.** One query, one join, all data at once. This is simple and correct for most list pages. The cost is that you load the full category object, even if you only need its name.

**Option C: Use `Select` to project only the fields you need into a DTO.** One query, only the columns you need, no tracking, no extra data. This is the fastest option for read-only lists. The cost is a little more code: you write the shape of the result by hand.

## Trade-offs

Option A is simple to write and terrible to run. It scales badly: double the products, double the queries. Option B is a one-word fix and solves the N+1 problem, but it can load more columns than you need, and the entities stay tracked, which costs memory. Option C is the fastest and the lightest, but it returns DTOs, not entities, so you cannot update them and save. That is fine for a list page, which never updates. Use B when you need the entity to edit later. Use C when the page only reads.

## My decision and why

For a read-only list, choose Option C: `Select` into a DTO, with `AsNoTracking`. For a page that will edit the data, choose Option B: `Include`. Never choose Option A. My rule is simple: a list endpoint runs a small, fixed number of queries, no matter how many rows it returns. If the query count grows with the row count, the code is wrong. Count the queries in development, before the users count the seconds.

## Code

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
// GOOD: one query with Include.
var withCategory = await db.Products
    .Include(p => p.Category)
    .ToListAsync();
```

```csharp
// BEST for a read-only list: one query, only the fields you need.
var list = await db.Products
    .AsNoTracking()
    .Select(p => new ProductDto(p.Id, p.Name, p.Price, p.Category!.Name))
    .ToListAsync();

public record ProductDto(int Id, string Name, decimal Price, string CategoryName);
```

## Line-by-line walkthrough

In the bad code, `ToListAsync()` runs one query and loads only products. The category is not loaded, and the navigation `p.Category` stays `null` — there is no lazy loading in this repo to fill it. Inside the loop, `FindAsync(p.CategoryId)` runs one extra query per product, so fifty products means fifty extra queries: 1 + 50 = 51. If the loop had read `p.Category!.Name` instead of querying, there would be no extra queries at all — the first read would throw a `NullReferenceException`, because the navigation is `null`. In the `Include` version, EF Core adds a `JOIN` to the category table, so one query returns products and categories together. In the best version, `AsNoTracking()` tells EF Core not to track the results, because a list page never saves them. That saves memory and time. `Select` builds a `ProductDto` with four fields only. EF Core turns that into SQL that selects four columns, not the whole row. The `record` is a small read-only type: a good shape for a DTO. Note that `p.Category!.Name` inside the `Select` is safe, unlike the same read in the loop: EF Core translates it into a SQL `JOIN`, it never reads a `null` navigation in C#.

## What can go wrong in production

N+1 is the most common cause of a slow list page, and it hides on small test data. With five products in dev, 6 queries feel instant. With 500 in production, 501 queries time out. A related bug looks similar but is different: reading an unloaded navigation property without `Include` throws a `NullReferenceException`, because there is no lazy loading to fill it — that crash is not N+1, and counting queries will not find it, because no extra query ever runs. `Include` on two collections at once can explode the result into a huge join, with the same row repeated many times. `AsNoTracking` on code that later calls `SaveChanges` means the change is silently lost, because nothing is tracked. Calling `ToListAsync()` early and then filtering in C# loads the whole table first. A `Select` that calls a C# method EF Core cannot translate throws at runtime, on the live site, not at compile time.

## How to debug it

Turn on query logging in development and count the queries for one page load. One page should run a handful of queries, not hundreds. If you see the same `SELECT` repeated with a different id each time, that is N+1. Fix it with `Include` or `Select`, then count again. Use `ToQueryString()` to print the SQL for a query without running it, and read it. Check for a `JOIN` where you expect one. If a query throws a translation error, the error message names the method EF Core could not turn into SQL. Move that work out of the query, after `ToListAsync`, or rewrite it in a form SQL understands.

## How I review this in a PR

I ask for the query count on every list endpoint. If the PR adds a loop that runs a query per row, I ask where the `Include` or the `Select` is. If it reads an unloaded navigation property, I ask why — without lazy loading that read is `null` and throws, not a query. If the endpoint only reads, I ask why it is not `AsNoTracking` and why it returns entities instead of a DTO. If the query has no `Take`, I ask for a page size. I also check the SQL, not just the LINQ, because LINQ that looks short can make SQL that is very long. A PR that adds a list without a query count is not ready.

## Common mistakes

- Running a query per row inside a loop instead of loading the related data once with `Include` or `Select`.
- Reading an unloaded navigation property and expecting a query: without lazy loading it is `null` and throws a `NullReferenceException`.
- Testing with five rows and shipping a query that fails with five hundred.
- Using `Include` for a read-only list when `Select` would be lighter.
- Forgetting `AsNoTracking` on read-only queries.
- Calling `ToListAsync()` before `Where`, so the filter runs in memory.
- Using two `Include` calls on collections and getting a huge duplicated join.
- Putting a C# method inside a `Select` that EF Core cannot translate to SQL.

---

← Previous: [Relationships](03-relationships.md) | [Next: Transactions →](05-transactions.md) | [↑ Level contents](../README.md)
