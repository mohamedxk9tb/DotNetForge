# 02 — CQRS

## TL;DR

I split reads from writes: they have different jobs.
My Command side keeps the rules. My Query side stays fast and simple.

## The problem I hit

I had a shop API: one endpoint created an order, another listed orders for the admin dashboard — order, customer, products, total, and status in one screen.

At first, I used one model for both. The read got slow, so I added joins. The write side grew too: stock checks, discounts, emails. The same Order class had 30 fields: half reads, half writes.

Then I changed the read query, and order creation broke. The dashboard is read 1000 times per minute, creation, 10 times per minute. One model serves neither well.

> ⚠️ **Watch out:** a Query handler must never change data: "mark as viewed" inside a Query turns a read into a write, and caching breaks.

## How it works

CQRS Lite: separate Command and Query handlers, one database. No MediatR package — MediatR is a library that routes commands and queries through one mediator, and this track does not use it — just interfaces and small handlers. Two small interfaces, one method each — I define them once, before any handler:

```csharp
public interface ICommandHandler<TCommand, TResult>
{
    Task<TResult> HandleAsync(TCommand command, CancellationToken ct = default);
}

public interface IQueryHandler<TQuery, TResult>
{
    Task<TResult> HandleAsync(TQuery query, CancellationToken ct = default);
}
```

This demo keeps one shared in-memory store: both handlers use the same `List<OrderDetailsDto>` — a demo simplification, not the full pattern. In a real app the Command writes a write model `Order`; a projection builds the read DTO — the two sides never share one list.

```csharp
public sealed record CreateOrderCommand(string CustomerName, List<OrderItem> Items);
public sealed record OrderItem(Guid ProductId, int Quantity);
public sealed record GetOrderByIdQuery(Guid OrderId);
public sealed record OrderDetailsDto(Guid Id, string CustomerName, decimal Total, int ItemCount, string Status);

// The store is the server's price list. Prices come from here, never from the client.
public sealed class CreateOrderHandler(IReadOnlyDictionary<Guid, decimal> prices, List<OrderDetailsDto> store)
    : ICommandHandler<CreateOrderCommand, Guid>
{
    public Task<Guid> HandleAsync(CreateOrderCommand command, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(command.CustomerName))
            throw new ArgumentException("Customer name is required.");
        if (command.Items.Count == 0)
            throw new ArgumentException("An order needs at least one item.");

        // Prices come from my own store. A price from the client is input I do not trust.
        var total = 0m;
        foreach (var item in command.Items)
        {
            if (item.Quantity <= 0)
                throw new ArgumentException("Quantity must be positive.");
            if (!prices.TryGetValue(item.ProductId, out var price) || price <= 0)
                throw new ArgumentException("Unknown product or bad price.");
            total += price * item.Quantity;
        }

        var id = Guid.NewGuid();
        store.Add(new OrderDetailsDto(id, command.CustomerName, total, command.Items.Count, "Created"));
        return Task.FromResult(id);
    }
}

public sealed class GetOrderByIdHandler(List<OrderDetailsDto> store)
    : IQueryHandler<GetOrderByIdQuery, OrderDetailsDto>
{
    public Task<OrderDetailsDto?> HandleAsync(GetOrderByIdQuery query, CancellationToken ct = default)
        => Task.FromResult(store.FirstOrDefault(o => o.Id == query.OrderId));
}
```

The walkthrough:

- `CreateOrderCommand` is a record: only input data, no logic. Its items carry a product Id and quantity, no price.
- I load the price with `TryGetValue`: a missing product errors, not crashes.
- I check `price > 0 && quantity > 0` for every line before computing the total.
- `GetOrderByIdHandler` finds by Id only: no rules, no side effects; a missing order returns null, so the caller returns 404.
- `OrderDetailsDto` is a read model for the screen, no extra fields.

> 💡 **Why this matters:** a dashboard change cannot break the write rules — the two sides share no handler. But the two sides still share one store here, so a change to the shared `OrderDetailsDto` shape can break the Command. I change the read model without touching the write rules — in a real app I split the store as well.

![CQRS Lite: separate handlers, one store](../../assets/cqrs-flow.svg)

Read the diagram: the client sends a Command down the top path — its handler checks the rules and writes to the shared store. The client sends a Query down the bottom path — its handler reads the same store and shapes a DTO for the screen. Two handlers, one store: CQRS Lite. Full CQRS adds a second database, synced by events: every write publishes an event, and a listener applies it to the read database, so the two agree a moment later, not at once. I use it only for heavy reads.

![CQRS Lite, animated](../../assets/animated/cqrs-flow.svg)

## What can go wrong

- **Query that writes.** A developer adds "mark as viewed" inside a Query handler. Now reads change data and caching breaks. I never write in a Query.
- **Command that returns a big read model.** The client depends on 50 fields. I return only the Id or a small result.

## When to use it

| Situation | My call |
|---|---|
| Small CRUD app, reads and writes look the same | One model, no split. |
| Growing product, dashboard reads differ from writes | CQRS Lite: separate handlers, one database. |
| Reads in the thousands per minute, slow with indexes | Full CQRS: separate read database, synced by events. |
| A 3-endpoint API, 100 users a day | One model. Full CQRS here is over-engineering. |

## Try it

1. I take one endpoint that creates and lists orders.
2. I write `CreateOrderCommand` + `CreateOrderHandler` for the write side.
3. I write `GetOrderByIdQuery` + `GetOrderByIdHandler` for the read side.
4. After note 03 (Testing with xUnit), I write a test: a Command with quantity 0 throws; a Query for a missing Id returns null.

> 📌 **Remember:** a Command changes data and returns a small result. A Query only reads and returns a DTO for one screen.

## Exit checklist

- [ ] No Query handler changes data. I search Query handlers for `Add`, `Save`, `Update`: none.
- [ ] No Command handler returns a big read model.
- [ ] Prices come from the server store, never the client.
- [ ] I know when Full CQRS is not needed.

---

← Previous: [Clean Architecture](01-clean-architecture.md) | [Next: Testing with xUnit →](03-testing-xunit.md) | [↑ Level contents](../README.md)

Official docs: [CQRS pattern — Microsoft Learn](https://learn.microsoft.com/en-us/azure/architecture/patterns/cqrs)

Task: [task2.md](../tasks/task2.md) | Example: [02-cqrs.cs](../examples/02-cqrs.cs)
