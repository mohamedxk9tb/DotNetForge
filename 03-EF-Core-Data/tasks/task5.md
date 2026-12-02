# Task 5 — Make an Order Atomic

Related note: [notes/05-transactions.md](../notes/05-transactions.md)

## Goal

Build a `PlaceOrder` method that creates an order and reduces stock in one atomic step, and prove that a failure leaves the database unchanged.

## Steps

1. Add an `Order` class: `Id`, `ProductId`, `Quantity`, and `CreatedAt`. Add `DbSet<Order>` to the context and migrate.
2. Write `PlaceOrderAsync`: load the product, check that stock is enough, reduce the stock, add the order, and call `SaveChangesAsync` once.
3. Seed one product with stock of 5. Place an order for 2. Check the stock is now 3 and the order exists.
4. Try to order 10 of the same product. The method must throw, the stock must stay 3, and no order row must be created.
5. Break it on purpose: add a second `SaveChangesAsync` after the first one, and make the second one fail (for example, by adding an order with a bad `ProductId`). Run it, then check the database: did the stock change survive? Write down what happened and why.
6. Fix it back to one save, or wrap the two saves in an explicit transaction with `BeginTransactionAsync`, `CommitAsync`, and `RollbackAsync` in a `catch`. Repeat step 5 and check that nothing was saved.

## Acceptance Criteria

- [ ] `PlaceOrderAsync` saves the order and the stock change with one `SaveChangesAsync`.
- [ ] A valid order reduces stock by the right amount and creates one order row.
- [ ] An order for more than the stock throws, and the database is unchanged.
- [ ] The broken two-save version is tested and its result is recorded.
- [ ] The fixed version (one save, or explicit transaction) passes the same failure test with no partial save.

## My Review Checklist

- [ ] Is one business action one transaction, with no middle state?
- [ ] Does the error path roll back and tell the caller the order failed?
- [ ] Is there a test where the second step fails and the first change is gone?
- [ ] Does the code call any external service inside the transaction? It must not.
- [ ] What stops two buyers from taking the last item at once? Write the answer, even if the fix is a next step.
