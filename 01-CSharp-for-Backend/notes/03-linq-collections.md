# 03 — LINQ and Collections

## TL;DR

I describe what I want from a collection with a LINQ chain — `Where`, `GroupBy`, `Select`, `OrderByDescending` — and I call `ToList()` once, at the end, after the filter. LINQ is lazy: the query runs only when I use its result.

## The problem I hit

I needed a report: total sales per customer, only for paid orders, sorted by total. I used to write three loops, a dictionary, and a sort by hand. It was 80 lines long, it worked, and a month later nobody could read it. Then the report got slower. The list had 100,000 orders, and my code looped over the full list three times and built three new lists I did not need. The page took 10 seconds. My code did more work than the question asked for, and the work was hidden inside loops.

> 💡 **Why this matters:** a LINQ chain reads like the business question, so a reader sees the intent in one line instead of tracing loops.

## How it works

```csharp
var orders = new List<Order>
{
    new(1, "Sara", 100m, true),
    new(2, "Omar", 250m, true),
    new(3, "Sara", 50m, false),
    new(4, "Omar", 75m, true),
    new(5, "Lina", 300m, true),
};

// Where filters. GroupBy groups. Select shapes the result.
// OrderByDescending sorts. ToList runs the query once, now.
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

// FirstOrDefault returns null when nothing matches. I handle that null.
var bigOrder = orders.FirstOrDefault(o => o.Total > 200);
Console.WriteLine(bigOrder?.Customer ?? "No big order");

// Any answers a yes-or-no question without building a list.
bool hasUnpaid = orders.Any(o => !o.IsPaid);
Console.WriteLine($"Has unpaid: {hasUnpaid}");

public sealed record Order(int Id, string Customer, decimal Total, bool IsPaid);
```

`Where` keeps only paid orders, `GroupBy` groups them by customer, `Select` turns each group into a small result with its sum, and `OrderByDescending` sorts largest first. Without `ToList()`, the query would run again each time I loop over it — and if the source list changed between runs, I would get different results.

> ⚠️ **Watch out:** `Count()` is only a trap on a lazy sequence. On a `List<T>`, `Count` is a property and it is O(1) — it does not loop. The slow case is `Count()` on a lazy `IEnumerable<T>`, which walks the whole sequence, and `Count()` inside a loop, which walks it on every iteration.

## What can go wrong

I call `ToList()` too early, and I load all the data into memory first, then throw most of it away. I filter first, then materialize. I use `First()` where no match would crash, instead of `FirstOrDefault` with a null check. I run a query inside a loop instead of once outside it. And I use `Count() > 0` to check emptiness when `Any()` stops at the first match.

> 📌 **Remember:** lazy means "runs when used". If I pass a query around without `ToList()`, it runs again on every use.

## When to use it

| Case | What I use |
| --- | --- |
| Filter, group, sort, sum over a collection | A LINQ method chain, `ToList()` once at the end |
| "Is there any?" | `Any()`, never `Count() > 0` on a lazy sequence |
| "How many are in this list?" | `List<T>.Count` — it is O(1) |
| Early exit or complex state | A manual loop — LINQ is not the answer to everything |
| A query I use twice | I store the `ToList()` result in a variable once |

## Try it

1. Copy the code above into a new console project and run it.
2. Move `ToList()` before `Where`, store the result in a variable, and print its `Count`: it is 5 — the whole list — even though only 4 orders are paid. The early `ToList()` loaded a row the filter then threw away.
3. Build a query, add an item to the list, then loop over the query — and watch the new item appear.

## Exit checklist

- [ ] `ToList()` is called once, at the end of the chain, after the filter.
- [ ] `FirstOrDefault` always has a null check; `First()` is never used on data that may be missing.
- [ ] No LINQ query runs inside a loop.
- [ ] `Any()` is used for emptiness checks, not `Count() > 0`.

---

← Previous: [Records and Immutability](02-records-and-immutability.md) | [Next: Async and Await →](04-async-await.md) | [↑ Level contents](../README.md)

Task: [task3.md](../tasks/task3.md) | Example: [03-linq-collections.cs](../examples/03-linq-collections.cs)
