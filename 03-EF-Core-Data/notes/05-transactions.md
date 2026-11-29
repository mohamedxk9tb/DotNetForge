# 05 — Transactions

## The real problem

A customer buys a product. The code does two things: it creates an order, and it reduces the product stock by one. Between those two steps, the server crashes. The order is saved, but the stock was never reduced. The store now sells the same last item twice. Or the opposite happens: the stock is reduced, but the order is lost, and the customer paid for nothing. Half a business action is worse than no action. A transaction makes the two steps one step: either both happen, or neither happens. There is no middle state.

## Options

**Option A: Save each change separately, with no transaction.** Each `SaveChangesAsync` is its own small transaction, but the two saves are not linked. If the second one fails, the first one stays. This is the default when you call save twice, and it is the cause of the lost order above.

**Option B: Do all changes, then call `SaveChangesAsync` once.** EF Core wraps one `SaveChangesAsync` call in a transaction by itself. If any part fails, nothing is saved. This is correct when all the work happens in one context and one save. It is simple, and it is enough for many cases.

**Option C: Open an explicit transaction and control it by hand.** You call `BeginTransactionAsync`, do the work, then `CommitAsync`. If anything fails, you call `RollbackAsync`. This is needed when you call `SaveChangesAsync` more than once, or when you mix EF Core with raw SQL in the same unit of work.

## Trade-offs

Option A is easy to write and wrong for any action with two effects. The cost of the bug is real money. Option B is simple and safe, and you should use it whenever one save is enough. It costs nothing extra. Option C gives full control, but it is more code, and you must remember to commit, roll back, and dispose. A transaction held too long also blocks other users: while your transaction is open, the database may lock the rows you touched. Keep transactions short.

## The senior decision and why

Use Option B by default: one `SaveChangesAsync` for one business action. Use Option C only when one save is not enough, for example when you must save, then use the new id, then save again. The senior rule is that a business action is atomic: it either fully happens or fully does not happen.

## Code

```csharp
// One save: EF Core wraps this in a transaction for you.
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

```csharp
// Explicit transaction: needed when you save more than once.
await using var transaction = await db.Database.BeginTransactionAsync();
try
{
    await db.SaveChangesAsync();
    await db.SaveChangesAsync(); // Second save, same unit of work.
    await transaction.CommitAsync();
}
catch
{
    await transaction.RollbackAsync();
    throw;
}
```

## Line-by-line walkthrough

`FindAsync(productId)` loads the product by its key. If it is `null`, there is no such product. The stock check happens before any change, so a bad order never starts. `product.Stock -= quantity` changes the tracked entity in memory; nothing is saved yet. `db.Orders.Add(order)` marks the new order to be inserted. One `SaveChangesAsync` then writes both changes inside a single transaction: if the insert fails, the stock change is rolled back too. In the explicit version, `BeginTransactionAsync` opens the transaction. `await using` makes sure it is disposed even if the code throws. The two saves run inside it. `CommitAsync` makes the changes permanent. If any line throws, the `catch` runs `RollbackAsync`, which undoes everything, and `throw` passes the error up so the caller knows the order failed.

## What can go wrong in production

Two customers buying the last item at the same time can both pass the stock check, then both save, and the stock goes below zero. That is a race condition, and a plain transaction does not fix it by itself. You need a check that runs in the database, like a concurrency token or a conditional update. A long transaction that calls an external payment API while holding a database lock will block other orders and time out. A missing `await` on `CommitAsync` can let the code continue before the commit finishes. A transaction that is never committed or rolled back leaks a connection. Retrying a failed transaction without care can charge a customer twice.

## How to debug it

First, reproduce the failure: stop the code between the two saves and see what the database holds. If step one is saved and step two is not, you have no transaction. Second, log the SQL and look for `BEGIN TRANSACTION` and `COMMIT`. Third, check the row after the failure: a correct rollback leaves the old stock untouched. For the race condition, test with two requests at the same time, not one after the other. One request at a time will never show the bug. If the stock goes negative in that test, add a concurrency check: a `RowVersion` column, or an update that only succeeds when `Stock >= quantity`, and check how many rows were changed.

## How a senior would review this in a PR

A senior reads the money path first. The questions are: is this one business action, and does it save in one transaction? Where is the stock check, and what stops two requests from passing it at the same time? Does the code call an external service inside the transaction? If yes, that is a comment, not an approval: do the external call first, or move it out. Does the `catch` roll back and rethrow, or does it swallow the error and return success?

## Common mistakes

- Calling `SaveChangesAsync` twice for one order with no explicit transaction.
- Checking stock, then saving, with no protection against two buyers at once.
- Calling a payment API inside a database transaction.
- Catching the error, rolling back, and then returning success to the user.
- Forgetting `await` on `CommitAsync` or `RollbackAsync`.
- Holding a transaction open while waiting for user input or a slow network call.
- Using a transaction to fix bad design, instead of making the action one save.

---

← Previous: [Good Queries and the N+1 Problem](04-good-queries-n-plus-1.md) | [Next: Pagination and Filtering →](06-pagination-filtering.md) | [↑ Level contents](../README.md)
