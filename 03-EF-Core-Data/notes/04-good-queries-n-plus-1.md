# 04 — Good Queries and the N+1 Problem

## The real problem

The store page lists 50 products with their category names. The page takes 8 seconds. The code is short and looks clean: load the products, then for each product read `product.Category.Name`. But behind that loop, EF Core runs 51 queries: one for the products, and one more for each product's category. That is the N+1 problem. N is the number of products. One plus N queries. With 50 products it is slow. With 500 products it kills the page. The code did not look wrong. The database traffic was wrong, and no one saw it until users complained.

## Options

**Option A: Load products, then load each category in the loop.** This is the default when you read a navigation property without `Include`. It is easy to write and very easy to ship by accident. It is also the slowest option. Never do this on a list page.

**Option B: Use `Include` to load the category in the same query.** One query, one join, all data at once. This is simple and correct for most list pages. The cost is that you load the full category object, even if you only need its name.

**Option C: Use `Select` to project only the fields you need into a DTO.** One query, only the columns you need, no tracking, no extra data. This is the fastest option for read-only lists. The cost is a little more code: you write the shape of the result by hand.

## Trade-offs

Option A is simple to write and terrible to run. It scales badly: double the products, double the queries. Option B is a one-word fix and solves the N+1 problem, but it can load more columns than you need, and the entities stay tracked, which costs memory. Option C is the fastest and the lightest, but it returns DTOs, not entities, so you cannot update them and save. That is fine for a list page, which never updates. Use B when you need the entity to edit later. Use C when the page only reads.

## The senior decision and why

For a read-only list, choose Option C: `Select` into a DTO, with `AsNoTracking`. For a page that will edit the data, choose Option B: `Include`. Never choose Option A. The senior rule is simple: a list endpoint runs a small, fixed number of queries, no matter how many rows it returns. If the query count grows with the row count, the code is wrong. Count the queries in development, before the users count the seconds.

## Code

```csharp
// BAD: N+1. One query for products, then one query per product.
var products = await db.Products.ToListAsync();
foreach (var p in products)
{
    Console.WriteLine(p.Category!.Name); // Each read is a new query.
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

In the bad code, `ToListAsync()` runs one query and loads only products. The category is not loaded. Inside the loop, `p.Category!.Name` forces EF Core to load that one category, so each loop step runs a new query. Fifty products means fifty extra queries. In the `Include` version, EF Core adds a `JOIN` to the category table, so one query returns products and categories together. In the best version, `AsNoTracking()` tells EF Core not to track the results, because a list page never saves them. That saves memory and time. `Select` builds a `ProductDto` with four fields only. EF Core turns that into SQL that selects four columns, not the whole row. The `record` is a small read-only type: a good shape for a DTO.

## What can go wrong in production

N+1 is the most common cause of a slow list page, and it hides on small test data. With five products in dev, 6 queries feel instant. With 500 in production, 501 queries time out. `Include` on two collections at once can explode the result into a huge join, with the same row repeated many times. `AsNoTracking` on code that later calls `SaveChanges` means the change is silently lost, because nothing is tracked. Calling `ToListAsync()` early and then filtering in C# loads the whole table first. A `Select` that calls a C# method EF Core cannot translate throws at runtime, on the live site, not at compile time.

## How to debug it

Turn on query logging in development and count the queries for one page load. One page should run a handful of queries, not hundreds. If you see the same `SELECT` repeated with a different id each time, that is N+1. Fix it with `Include` or `Select`, then count again. Use `ToQueryString()` to print the SQL for a query without running it, and read it. Check for a `JOIN` where you expect one. If a query throws a translation error, the error message names the method EF Core could not turn into SQL. Move that work out of the query, after `ToListAsync`, or rewrite it in a form SQL understands.

## How a senior would review this in a PR

A senior asks for the query count on every list endpoint. If the PR adds a loop that touches a navigation property, the senior asks where the `Include` is. If the endpoint only reads, the senior asks why it is not `AsNoTracking` and why it returns entities instead of a DTO. If the query has no `Take`, the senior asks for a page size. The senior also checks the SQL, not just the LINQ, because LINQ that looks short can make SQL that is very long. A PR that adds a list without a query count is not ready.

## Common mistakes

- Reading a navigation property inside a loop without `Include`.
- Testing with five rows and shipping a query that fails with five hundred.
- Using `Include` for a read-only list when `Select` would be lighter.
- Forgetting `AsNoTracking` on read-only queries.
- Calling `ToListAsync()` before `Where`, so the filter runs in memory.
- Using two `Include` calls on collections and getting a huge duplicated join.
- Putting a C# method inside a `Select` that EF Core cannot translate to SQL.

---

← Previous: [Relationships](03-relationships.md) | [Next: Transactions →](05-transactions.md) | [↑ Level contents](../README.md)
