# 05 — Transactions

## TL;DR

One business action is one transaction: it either fully happens or fully does not happen — no middle state where the order exists but the stock was never reduced.

## The problem I hit

A customer bought a product. My code created an order, then reduced the stock. Between those two steps, the server crashed: the order was saved, but the stock was never reduced. My store sold the same last item twice. Half a business action is worse than no action.

## How it works

```csharp
// One save: EF Core wraps this in a transaction for me.
public async Task<Order> PlaceOrderAsync(StoreDbContext db, int productId, int quantity)
{
    var product = await db.Products.FindAsync(productId);
    if (product is null || product.Stock < quantity)
    {
        throw new InvalidOperationException("Not enough stock.");
    }

    product.Stock -= quantity;
    var order = new Order { ProductId = productId, Quantity = quantity };
    db.Orders.Add(order);

    await db.SaveChangesAsync();
    return order;
}
```

One `SaveChangesAsync` writes both changes inside a single transaction: if the insert fails, the stock change rolls back too. I use this by default.

```csharp
// Explicit transaction: the second save needs the id from the first.
await using var transaction = await db.Database.BeginTransactionAsync();
try
{
    var product = await db.Products.FindAsync(productId);
    if (product is null || product.Stock < quantity)
    {
        throw new InvalidOperationException("Not enough stock.");
    }

    product.Stock -= quantity;
    var order = new Order { ProductId = productId, Quantity = quantity };
    db.Orders.Add(order);
    await db.SaveChangesAsync();

    db.AuditLogs.Add(new AuditLog
    {
        OrderId = order.Id,
        Message = $"Order {order.Id} placed."
    });
    await db.SaveChangesAsync();

    await transaction.CommitAsync();
}
catch
{
    await transaction.RollbackAsync();
    throw;
}
```

The second save writes a log row that needs the order id from the first save. That is a real reason for two saves — but for this audit log alone, one save with a navigation property does the same job, and I prefer it:

```csharp
// The audit table. The context needs one line for it:
// public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
public class AuditLog
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public required string Message { get; set; }
}

// Order also needs: public List<AuditLog> AuditLogs { get; set; } = [];
```

```csharp
// One save, no explicit transaction: the navigation property lets
// EF Core fill in the order id itself.
var order = new Order { ProductId = productId, Quantity = quantity };
order.AuditLogs.Add(new AuditLog { Message = "Order placed." });
db.Orders.Add(order);
await db.SaveChangesAsync();
```

I open an explicit transaction when one save cannot hold the work — for example when the second step is raw SQL that must read the row the first save just wrote. `await using` disposes the transaction when the block ends, even if the code throws — that is what releases the database lock — and the `catch` rolls back and rethrows, so the caller knows the order failed.

### The race: two buyers, one last item

A plain transaction does not fix this. Two customers can both pass the stock check, then both save: each reads stock `1` and writes `0`, so the last writer wins and the final stock is `0`, not `-1`. The real harm is overselling — two orders for one item. My fix runs in the database: a conditional update that only succeeds when `Stock >= quantity`, and I check the rows changed.

```csharp
// In the store-api: zero rows changed means the second buyer lost.
var affected = await db.Products
    .Where(p => p.Id == id && p.Stock >= request.Quantity)
    .ExecuteUpdateAsync(p => p.SetProperty(x => x.Stock, x => x.Stock - request.Quantity));

if (affected == 0)
{
    return Results.BadRequest(new { Error = "Not enough stock." });
}
```

```mermaid
flowchart LR
    A[Buyer A reads stock 1] --> B[Buyer B reads stock 1]
    B --> C[Buyer A saves stock 0]
    C --> D[Buyer B saves stock 0]
    D --> E[Two orders, one item: oversold]
    E --> F[Fix: UPDATE WHERE Stock >= quantity, check rows changed]
```

Read the diagram: both buyers read stock 1 before either one saves, so both save stock 0 and I sell one item twice. The fix is the last box: a conditional update in the database, where the number of rows changed is the answer — zero rows means the second buyer lost.

`ExecuteUpdateAsync` runs the update in the database without loading the rows into memory: the `WHERE` is the check, and the number of rows changed is the answer. The other database-side fix is a concurrency token: a `RowVersion` (`byte[]`) column the database changes on every update — EF Core checks it on save and throws if another request changed the row first, so the second buyer loses instead of overselling.

> 💡 **Why this matters:** the check in C# and the save are two separate steps. Another request can slip between them. Only a database-side check closes that gap.

## What can go wrong

- A long transaction that calls a payment API while holding a database lock blocks other orders and times out. (A lock is the database holding the rows this transaction touched, so no other transaction can change them until it finishes.) I never call an external service inside one.
- A missing `await` on `CommitAsync` lets the code continue before the commit finishes.
- A transaction that is never committed or rolled back leaks a connection.
- Retrying a failed transaction without care can charge a customer twice.

> ⚠️ **Watch out:** I test the race with two requests at the same time, not one after the other — one at a time never shows the bug.

## When to use it

| Situation | My choice |
|---|---|
| One business action, one save | One `SaveChangesAsync` — the transaction is free |
| More than one save, or EF Core + raw SQL | Explicit transaction with commit and rollback |
| An external call (payment, email) | Outside the transaction |

## Try it

1. I stop the code between the two saves and check the database: if step one is saved and step two is not, I have no transaction.
2. I log the SQL and look for `BEGIN TRANSACTION` and `COMMIT`.
3. I send two purchase requests at the same time for the last item: only one may succeed, and the stock must never go below zero.

> 📌 **Remember:** a business action is atomic. If I cannot say what "all or nothing" means for my endpoint, I have not designed it.

## Exit checklist

- [ ] One business action saves in one transaction.
- [ ] My stock check runs in the database, and I check rows changed.
- [ ] No external call sits inside a transaction.
- [ ] My error path rolls back and tells the caller the order failed.

---

← Previous: [Good Queries and the N+1 Problem](04-good-queries-n-plus-1.md) | [Next: Pagination and Filtering →](06-pagination-filtering.md) | [↑ Level contents](../README.md)

Task: [task5.md](../tasks/task5.md) | Example: [05-transactions.cs](../examples/05-transactions.cs)
