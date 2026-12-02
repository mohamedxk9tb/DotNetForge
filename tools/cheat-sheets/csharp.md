# C# for Backend — Cheat Sheet

Short tables for the C# you use every day in backend work. For full lessons, see Level 1.

## Common Types

| Type | Use it for | Example |
|---|---|---|
| `int` | Whole numbers | `int count = 5;` |
| `long` | Big whole numbers | `long views = 9_000_000;` |
| `decimal` | Money, exact math | `decimal price = 19.99m;` |
| `double` | Fast math, not money | `double rate = 1.5;` |
| `bool` | True or false | `bool isActive = true;` |
| `string` | Text | `string name = "Ali";` |
| `DateTime` | Date and time | `DateTime now = DateTime.UtcNow;` |
| `Guid` | Unique ID | `Guid id = Guid.NewGuid();` |

Use `decimal` for money. Never use `double` for money. Use `DateTime.UtcNow`, not local time, in backend code.

## Records vs Classes

| | `record` | `class` |
|---|---|---|
| Best for | Data that moves around (DTOs, results) | Things with behavior and state |
| Equality | By value (same data = equal) | By reference (same object = equal) |
| Change | `with` makes a copy with one change | Change fields in place |

```csharp
public record ProductDto(int Id, string Name, decimal Price);
public record OrderCreated(int OrderId, DateTime CreatedAt);
```

## Nullable Reference Types

| Code | Meaning |
|---|---|
| `string name` | Must never be null |
| `string? name` | Can be null, check first |
| `name!` | "I know it is not null" (use rarely) |
| `name ?? "Guest"` | Use `"Guest"` when `name` is null |

## LINQ — The 10 You Need

| Method | What it does |
|---|---|
| `Where(x => ...)` | Keep only items that match |
| `Select(x => ...)` | Change each item into something else |
| `FirstOrDefault(x => ...)` | First match, or `null` |
| `SingleOrDefault(x => ...)` | The only match, or `null` (fails if two match) |
| `OrderBy(x => ...)` / `OrderByDescending` | Sort |
| `Take(n)` / `Skip(n)` | Paging: skip N, take N |
| `Count()` / `Any()` | How many / is there any |
| `Sum(x => ...)` / `Average(x => ...)` | Math on a list |
| `GroupBy(x => ...)` | Group items by a key |
| `ToList()` | Run the query and get a list |

```csharp
// Real fields from the Level 5 capstone models: Product.Price, Order.Total,
// Order.Status (a string: "Created", "Shipped", "Cancelled").
var cheap = products.Where(p => p.Price < 100).OrderBy(p => p.Price).Take(10).ToList();
var total = orders.Where(o => o.Status == "Created").Sum(o => o.Total);
```

## Async and Await

| Rule | Why |
|---|---|
| Use `async Task` for methods that wait (DB, HTTP, files) | The thread is free to do other work |
| `await` the call, do not block with `.Result` | `.Result` can freeze your app |
| Name async methods with `Async` at the end | `GetOrdersAsync()` |
| `async Task` not `async void` | `void` hides errors (only for events) |
| Use `CancellationToken` for long work | Lets the caller cancel |

```csharp
public async Task<Product?> GetProductAsync(int id, CancellationToken ct)
{
    return await _db.Products.FirstOrDefaultAsync(p => p.Id == id, ct);
}
```

## Pattern Matching

```csharp
// Order.Status is a string in this repo ("Created", "Shipped", "Cancelled").
// There is no OrderStatus enum — this switch matches the real field.
string label = order.Status switch
{
    "Created" => "Waiting for payment",
    "Shipped" => "On its way",
    "Cancelled" => "Closed",
    _ => "Unknown"
};
```
