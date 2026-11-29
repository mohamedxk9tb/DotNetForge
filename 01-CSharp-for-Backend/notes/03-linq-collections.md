# 03 — LINQ and Collections

## The real problem

A manager asks for a report: total sales per customer, only for paid orders, sorted by total. A junior writes three loops, a dictionary, and a sort by hand. It is 80 lines long. It works, but a month later nobody can read it. Then the report gets slower. The list has 100,000 orders. The code loops over the full list three times and builds three new lists it does not need. The page takes 10 seconds. The problem is the code does more work than the question asks for, and the work is hidden inside loops.

## Options

Option 1: Write manual loops with `for` and `foreach`. You control every step. It is clear for a simple task, but it gets long and error-prone for a real report.

Option 2: Use LINQ with method syntax: `Where`, `Select`, `OrderBy`, `GroupBy`. You describe what you want, not how to loop. The code is short and reads like the question.

Option 3: Use LINQ query syntax, which looks like SQL: `from o in orders where o.IsPaid select o`. Some developers find it easier to read for a complex query.

## Trade-offs

Option 1 gives you full control and no hidden cost. You lose readability. A bug in one loop is easy to miss, and a change in the rules means you must rewrite the loop.

Option 2 is short and clear. You gain code that matches the business question. You lose some control over when the work runs, because LINQ is lazy. A query does nothing until you use its result. That can surprise you.

Option 3 is the same as Option 2 under the hood. The compiler turns it into method calls. You gain a familiar shape for people who know SQL. You lose nothing, but most backend code uses method syntax, so mixing both styles in one codebase can look messy.

## The senior decision and why

Use Option 2, LINQ method syntax, for most collection work in a backend. Use a manual loop only when you need early exit, complex state, or clear performance control. A LINQ chain that says `Where(...).GroupBy(...).Select(...)` tells the reader the intent in one line. A loop hides the intent inside the steps. The senior also knows LINQ is lazy, so they call `ToList()` once, at the end.

## Code

```csharp
public sealed record Order(int Id, string Customer, decimal Total, bool IsPaid);

var orders = new List<Order>
{
    new(1, "Sara", 100m, true),
    new(2, "Omar", 250m, true),
    new(3, "Sara", 50m, false),
    new(4, "Omar", 75m, true),
    new(5, "Lina", 300m, true),
};

// Where filters. Select shapes the result. OrderByDescending sorts.
var paidTotals = orders
    .Where(o => o.IsPaid)
    .GroupBy(o => o.Customer)
    .Select(g => new { Customer = g.Key, Total = g.Sum(o => o.Total) })
    .OrderByDescending(x => x.Total)
    .ToList();

foreach (var row in paidTotals)
{
    Console.WriteLine($"{row.Customer}: {row.Total}");
}

// FirstOrDefault returns null when nothing matches. Handle that null.
var bigOrder = orders.FirstOrDefault(o => o.Total > 200);
Console.WriteLine(bigOrder?.Customer ?? "No big order");

// Any answers a yes or no question without building a list.
bool hasUnpaid = orders.Any(o => !o.IsPaid);
Console.WriteLine($"Has unpaid: {hasUnpaid}");
```

## Line-by-line walkthrough

`new List<Order> { ... }` builds the data. Each `new(1, "Sara", 100m, true)` uses target-typed `new`, so you do not repeat the type name.

`.Where(o => o.IsPaid)` keeps only paid orders. `o =>` is a lambda: a short function that takes one order and returns true or false.

`.GroupBy(o => o.Customer)` groups the paid orders by customer name. Each group has a `Key` (the name) and the orders in that group.

`.Select(g => new { ... })` turns each group into a small anonymous object with `Customer` and `Total`. `g.Sum(o => o.Total)` adds the totals in that group.

`.OrderByDescending(x => x.Total)` sorts the groups from the largest total to the smallest.

`.ToList()` runs the query now and stores the result. Without it, the query would run again each time you loop over it.

`FirstOrDefault` returns the first match or null. `?.` and `??` handle that null safely. `Any` is cheaper than `Count() > 0` because it stops at the first match.

## What can go wrong in production

The biggest trap is lazy evaluation. If you pass a LINQ query around without `ToList()`, it runs again each time you use it. If the source list changed between runs, you get different results. If the source is a database query, you may hit the database many times. Another trap is `Count()` on a large list inside a loop. It can turn a fast loop into a slow one. A third trap is calling `ToList()` too early. If you filter after `ToList()`, you load all the data into memory first, then throw most of it away. Filter first, then materialize.

## How to debug it

Break the chain. Run one step at a time and print the count after each step. If the final result is wrong, the bug is in the step where the count first goes wrong. If the query is slow, check where `ToList()` is called. If it is called before the filter, move the filter before it. If the same query runs twice, store the result in a variable once. Use a small test list with known values.

## How a senior would review this in a PR

A senior reads the chain from left to right and asks: does this match the business question? They check that `ToList()` is called once, at the right place. They check for `FirstOrDefault` without a null check, and for `First()` where no match would crash. They look for `Count() > 0` and suggest `Any()`. They check that the query does not run inside a loop. If it does, they ask for the result to be computed once outside the loop. They also check that the code does not mix query syntax and method syntax without a reason.

## Common mistakes

1. Forgetting that LINQ is lazy and running the same query many times.
2. Calling `ToList()` before `Where`, which loads data you do not need.
3. Using `First()` when the item may not exist, which throws.
4. Using `Count()` to check if a list is empty instead of `Any()`.
5. Running a LINQ query inside a loop instead of once outside it.
6. Sorting or grouping after `ToList()` when the database could have done it faster.
7. Using `Select` to change the original objects instead of creating new ones, which hides a side effect inside a query.

---

← Previous: [Records and Immutability](02-records-and-immutability.md) | [Next: Async and Await →](04-async-await.md) | [↑ Level contents](../README.md)
