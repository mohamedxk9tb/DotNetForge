# 05 — Transactions

## TL;DR

One business action is one transaction: it either fully happens or fully does not happen. There is no middle state where the order exists but the stock was never reduced.

## The problem I hit

A customer bought a product. My code created an order, then reduced the stock. Between those two steps, the server crashed. The order was saved, but the stock was never reduced. My store sold the same last item twice. Half a business action is worse than no action.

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

    await db.SaveChangesAsync(); // Order and stock change save together.
    return order;
}
```

One `SaveChangesAsync` writes both changes inside a single transaction: if the insert fails, the stock change is rolled back too. I use this by default.

```csharp
// Explicit transaction: real work happens between the two saves.
// Here I save the order first so I can use its new id in the audit
// log row, then I save the log row in the same transaction.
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
    await db.SaveChangesAsync(); // Save 1: the order now has an id.

    db.AuditLogs.Add(new AuditLog
    {
        OrderId = order.Id,
        Message = $"Order {order.Id} placed for product {productId}."
    });
    await db.SaveChangesAsync(); // Save 2: the log row uses that id.

    await transaction.CommitAsync();
}
catch
{
    await transaction.RollbackAsync();
    throw;
}
```

The second save does real work: it writes a log row that needs the order id from the first save. That is the only reason I open an explicit transaction. `await using` disposes it even if the code throws, and the `catch` rolls back and rethrows, so the caller knows the order failed.

```mermaid
flowchart LR
    A[Begin transaction] --> B[Save 1: order + stock]
    B --> C[Save 2: audit log with order id]
    C --> D[Commit]
    B --> E[Rollback on error]
    C --> E
```

### The race: two buyers, one last item

A plain transaction does not fix this. Two customers can both pass the stock check, then both save, and the stock goes below zero. My fix runs in the database: a conditional update that only succeeds when `Stock >= quantity`, and I check how many rows changed.

```csharp
// In the store-api purchase endpoint: zero rows changed means
// the second buyer lost, and I return "Not enough stock."
var affected = await db.Products
    .Where(p => p.Id == id && p.Stock >= request.Quantity)
    .ExecuteUpdateAsync(p => p.SetProperty(x => x.Stock, x => x.Stock - request.Quantity));

if (affected == 0)
{
    return Results.BadRequest("Not enough stock.");
}
```

💡 **Why this matters:** the check in C# and the save are two separate steps. Another request can slip between them. Only a database-side check closes that gap.

## What can go wrong

- A long transaction that calls a payment API while holding a database lock blocks other orders and times out. I never call an external service inside a transaction.
- A missing `await` on `CommitAsync` lets the code continue before the commit finishes.
- A transaction that is never committed or rolled back leaks a connection.
- Retrying a failed transaction without care can charge a customer twice.

⚠️ **Watch out:** I test the race with two requests at the same time, not one after the other. One request at a time will never show the bug.

## When to use it

| Situation | My choice |
|---|---|
| One business action, one save | One `SaveChangesAsync` — the transaction is free |
| More than one save, or EF Core + raw SQL | Explicit transaction with commit and rollback |
| An external call (payment, email) | Outside the transaction, before or after it |

## Try it

1. I stop the code between the two saves and check what the database holds. If step one is saved and step two is not, I have no transaction.
2. I log the SQL and look for `BEGIN TRANSACTION` and `COMMIT`.
3. I send two purchase requests at the same time for the last item. Only one may succeed, and the stock must never go below zero.

📌 **Remember:** a business action is atomic. If I cannot say what "all or nothing" means for my endpoint, I have not designed it yet.

## Exit checklist

- [ ] One business action saves in one transaction.
- [ ] My stock check runs in the database, and I check the rows changed.
- [ ] No external call sits inside a transaction.
- [ ] My error path rolls back and tells the caller the order failed.

---

← Previous: [Good Queries and the N+1 Problem](04-good-queries-n-plus-1.md) | [Next: Pagination and Filtering →](06-pagination-filtering.md) | [↑ Level contents](../README.md)
