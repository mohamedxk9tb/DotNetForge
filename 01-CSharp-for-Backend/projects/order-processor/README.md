# Order Processor

A small console app that processes orders. It uses all six topics from Level 1 together, in one real flow.

## How to run

You need the .NET 10 SDK. The project file is already in this folder, so just run it:

```bash
cd 01-CSharp-for-Backend/projects/order-processor
dotnet run
```

You need .NET 10 with nullable enabled. The project file (`OrderProcessor.csproj`) already has nullable enabled.

## What it does

1. Loads a list of orders with a fake async database call.
2. Prints total paid sales per customer with LINQ, sorted largest first.
3. Describes each order with a pattern matching switch expression.
4. Finds the first unpaid order, creates a paid version with `with`, and charges it with a fake async payment call.
5. Prints each discount code, or `NONE` when the code is null.

Expected output starts with paid sales per customer (`Lina: 560`, `Omar: 250`, `Sara: 90`), then one description line per order — including "Order 4 is a large paid order." — then the charge for the unpaid order.

## What it teaches

- Records: an order never changes in place. A status change creates a new version.
- Nullable: `DiscountCode` is `string?` because a code is optional. The code handles null with `??`.
- LINQ: `Where`, `GroupBy`, `Select`, and `OrderByDescending` answer the sales question in one chain.
- Async: loading and charging use `await` and a `CancellationToken`, so no thread is blocked while waiting.
- Exceptions: a bad total throws `ArgumentOutOfRangeException`. Cancellation is caught separately from unknown errors.
- Pattern matching: `Describe` is a switch expression with property and relational patterns.

## 3 decisions I made in the design

1. Orders are records, not classes with setters. A status change makes a new version with `with`, so the old version stays in the history and no other code can change it by accident. This removes shared mutable state bugs.

2. The discount code is `string?`, not an empty string. Null means "no code". An empty string would hide the difference between a missing code and a real code. The final total is a computed property on the record, so the discount rule lives in one place.

3. All waiting work is async with a timeout. `LoadOrdersAsync` and `ChargeAsync` take a `CancellationToken` from a source with a 10 second timeout. A hanging payment call cannot block the app forever, and cancellation is handled as a normal case, not a crash.
