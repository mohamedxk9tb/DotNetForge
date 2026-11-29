# 02 — CQRS

CQRS: split reads from writes, because they have different jobs.

## The real problem

You have a shop API. One endpoint creates an order. Another lists orders for the admin dashboard, which needs the order, customer name, product names, total, and status in one screen.

At first, you use one model for both. The read is slow, so you add joins. The query becomes a monster. The write side grows too: creating an order checks stock, checks credit, applies a discount, and sends an email. The same Order class now has 30 fields, half for reads, half for writes.

Then a developer changes the read query, and order creation breaks. The dashboard is read 1000 times per minute; creation happens 10 times per minute. One model cannot serve both well.

## Options

**Option A: One model for reads and writes (classic CRUD).** Simple, good for a small app. One class, one table, one repository. Bad when reads and writes grow apart. The model becomes a god object.

**Option B: CQRS Lite — separate Command and Query handlers, same database.** Keep one database, but split the code: a Command handler changes data, a Query handler reads data. Read models are simple DTOs, shaped for the screen. Write models keep the rules. This is the sweet spot for most apps.

**Option C: Full CQRS with separate read and write databases.** An event syncs writes to a read database, shaped for fast queries. Very fast reads, but very complex, and a write may not appear for a second. Use it only when reads are truly heavy.

## Trade-offs

CQRS Lite adds more files: a Command, a Handler, a Query, a Handler. For a tiny CRUD app, that is over-engineering. YAGNI applies. If your read and write models are the same, do not split them.

Full CQRS is much heavier: two databases, sync code, and eventual consistency. Do not use it until the read load proves you need it. CQRS does not fix a bad database design or missing indexes.

## The senior decision and why

A senior picks Option B for a growing product, and Option A for a small one. The split is cheap and the benefit is real. The write side keeps the rules. The read side is free to be fast and simple. A dashboard change cannot break order creation, because they do not share a handler.

The senior does NOT pick Full CQRS by default. Separate databases cost a lot to run. Split the code first; split the database only when the numbers force you to.

## Code

Hand-rolled CQRS. No MediatR package. No extra packages. Just interfaces and small handlers.

```csharp
public sealed record CreateOrderCommand(string CustomerName, List<OrderItem> Items);
public sealed record OrderItem(string ProductName, decimal Price, int Quantity);
public sealed record GetOrderByIdQuery(Guid OrderId);
public sealed record OrderDetailsDto(Guid Id, string CustomerName, decimal Total, int ItemCount, string Status);

public interface ICommandHandler<TCommand, TResult>
{
    Task<TResult> HandleAsync(TCommand command, CancellationToken ct = default);
}
public interface IQueryHandler<TQuery, TResult>
{
    Task<TResult?> HandleAsync(TQuery query, CancellationToken ct = default);
}

public sealed class CreateOrderHandler(List<OrderDetailsDto> store)
    : ICommandHandler<CreateOrderCommand, Guid>
{
    public Task<Guid> HandleAsync(CreateOrderCommand command, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(command.CustomerName))
            throw new ArgumentException("Customer name is required.");
        if (command.Items.Count == 0)
            throw new ArgumentException("An order needs at least one item.");
        var total = command.Items.Sum(i => i.Price * i.Quantity);
        var id = Guid.NewGuid();
        store.Add(new OrderDetailsDto(id, command.CustomerName, total, command.Items.Count, "Created"));
        return Task.FromResult(id);
    }
}

public sealed class GetOrderByIdHandler(List<OrderDetailsDto> store)
    : IQueryHandler<GetOrderByIdQuery, OrderDetailsDto>
{
    public Task<OrderDetailsDto?> HandleAsync(GetOrderByIdQuery query, CancellationToken ct = default)
    {
        return Task.FromResult(store.FirstOrDefault(o => o.Id == query.OrderId));
    }
}
```

## Line-by-line walkthrough

- `CreateOrderCommand` is a record: only input data, no logic.
- `GetOrderByIdQuery` is also a record. A Query never changes data. That is the core rule.
- `OrderDetailsDto` is a read model, shaped for the screen. No extra fields.
- `CreateOrderHandler` checks the rules: customer name is required, at least one item is required. The total is computed from the items.
- `GetOrderByIdHandler` does one thing: find by Id. No rules, no side effects. It returns null when the order is missing, so the caller can return 404.

## What can go wrong in production

- **Query that writes.** A developer adds "mark as viewed" inside a Query handler. Now a read changes data and caching breaks. Never write in a Query.
- **Command that returns a big read model.** The client depends on 50 fields. Return only the Id, or a small result.
- **Shared model creep.** The read DTO and the write model slowly become the same class again. Reviewers must catch this.
- **Eventual consistency surprise.** In Full CQRS, a user creates an order, refreshes, and it is not there yet. Support tickets follow.
- **Too many handlers.** A handler per screen is often enough.

## How to debug it

Ask first: is this a read bug or a write bug? If data is wrong after creation, debug the Command handler. If data is right in the database but wrong on screen, debug the Query handler: run the query by hand and check the mapping. If a GET is slow, check the SQL and indexes in the Query handler. Log the handler name, Id, and time taken.

## How a senior would review this in a PR

- Does any Query handler change data? Reject it. Queries are read-only.
- Does any Command handler return a big read model? Ask for a small result, usually just the Id.
- Are names clear? `CreateOrderCommand` is clear. `OrderCommand` is not.
- Is the read model shaped for one screen, not a copy of the table?
- Did the PR add Full CQRS without numbers? Ask for the load numbers. "It feels slow" is not enough.
- Are handlers small? One handler does one use case. If it is 200 lines, split it.

## Common mistakes

1. **Using MediatR as a magic box.** It hides the flow, so beginners cannot find the handler. Learn the hand-rolled version first.
2. **Calling a Command from a Query.** A read that triggers a write is a hidden side effect. It breaks caching.
3. **Returning entities from Queries.** Return DTOs. Entities carry lazy loading and extra fields the UI does not need.
4. **Splitting too early.** A team splits reads and writes on day one for a 3-endpoint API. Every change touches two handlers for no benefit.
5. **Forgetting the write-after-read rule.** After a Command, show its result, not a fresh query, or the user sees stale data and thinks the save failed.

---

← Previous: [Clean Architecture](01-clean-architecture.md) | [Next: Testing with xUnit →](03-testing-xunit.md) | [↑ Level contents](../README.md)
