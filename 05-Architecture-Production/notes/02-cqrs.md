# 02 — CQRS

**TL;DR:** I split reads from writes, because they have different jobs.
My Command side keeps the rules. My Query side stays fast and simple.

## The problem I hit

I had a shop API. One endpoint created an order. Another listed orders for the admin dashboard, which needs the order, customer name, product names, total, and status in one screen.

At first, I used one model for both. The read got slow, so I added joins. The write side grew too: it checks stock, applies a discount, and sends an email. The same Order class had 30 fields, half for reads, half for writes.

Then I changed the read query, and order creation broke. The dashboard is read 1000 times per minute; creation happens 10 times per minute. One model cannot serve both well.

> ⚠️ **Watch out:** a Query handler must never change data. If I add "mark as viewed" inside a Query, a read becomes a write, and caching breaks.

## How it works

I use CQRS Lite: separate Command and Query handlers, one database. No MediatR package. Just interfaces and small handlers.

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

The walkthrough, in short:

- `CreateOrderCommand` is a record: only input data, no logic. Its items carry a product Id and a quantity — no price.
- I load the price with `TryGetValue`. A missing product is an error, not a crash.
- I check `price > 0 && quantity > 0` for every line before I compute the total.
- `GetOrderByIdHandler` finds by Id only. No rules, no side effects. It returns null when the order is missing, so the caller can return 404.
- `OrderDetailsDto` is a read model, shaped for the screen. No extra fields.

> 💡 **Why this matters:** a dashboard change cannot break order creation, because the two sides do not share a handler. I change the read model without touching the write rules.

## What can go wrong

- **Query that writes.** A developer adds "mark as viewed" inside a Query handler. Now a read changes data and caching breaks. I never write in a Query.
- **Command that returns a big read model.** The client depends on 50 fields. I return only the Id, or a small result.

## When to use it

| Situation | My call |
|---|---|
| Small CRUD app, reads and writes look the same | One model. I do not split. |
| Growing product, dashboard reads differ from order writes | CQRS Lite: separate handlers, one database. |
| Reads in the thousands per minute, slow even with indexes | Full CQRS: separate read database, synced by events. |
| A 3-endpoint API, 100 users a day | One model. Full CQRS here is over-engineering. |

## Try it

1. I take one endpoint that both creates and lists orders.
2. I write `CreateOrderCommand` + `CreateOrderHandler` for the write side.
3. I write `GetOrderByIdQuery` + `GetOrderByIdHandler` for the read side.
4. I write a test: a Command with a quantity of 0 throws; a Query for a missing Id returns null.

> 📌 **Remember:** a Command changes data and returns a small result. A Query only reads and returns a DTO shaped for one screen.

## Exit checklist

- [ ] No Query handler changes data. I search for `Add`, `Save`, `Update` inside Query handlers: none.
- [ ] No Command handler returns a big read model.
- [ ] Prices come from the server store, never from the client.
- [ ] I can show load numbers before I pick Full CQRS.

---

← Previous: [Clean Architecture](01-clean-architecture.md) | [Next: Testing with xUnit →](03-testing-xunit.md) | [↑ Level contents](../README.md)

Official docs: [CQRS pattern — Microsoft Learn](https://learn.microsoft.com/en-us/azure/architecture/patterns/cqrs)
