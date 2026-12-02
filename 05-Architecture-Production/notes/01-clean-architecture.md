# 01 — Clean Architecture

**TL;DR:** I keep my business rules in the center, and I keep the database, the web framework, and email on the outside.
The rule is one line: the Domain must not know about SQL, HTTP, or email.

## The problem I hit

I built a small shop API. My controller talked to the database directly. It also sent emails and checked prices. It worked.

Six months later, my boss said: "Change the database to PostgreSQL." Database code lived in 20 places. Then: "Add a new payment provider." I changed order code in 5 places and forgot one. Orders broke. Customers paid, but no order was saved.

A small change breaks many places, and a test needs a real database and a real email server. I cannot test one small rule alone.

> ⚠️ **Watch out:** if I copy a price check into the controller "just for now", it will live in two places within a week, and the two copies will drift apart.

## How it works

I split the code into four layers. Dependencies point inward, never outward.

```mermaid
flowchart LR
    Api --> Application
    Application --> Domain
    Infrastructure --> Application
```

```csharp
namespace Shop.Domain;

public sealed class Order
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public List<OrderLine> Lines { get; private set; } = new();
    public decimal Total => Lines.Sum(l => l.Price * l.Quantity);

    public void AddLine(string productName, decimal price, int quantity)
    {
        if (string.IsNullOrWhiteSpace(productName))
            throw new ArgumentException("Product name is required.", nameof(productName));
        if (price <= 0 || quantity <= 0)
            throw new ArgumentException("Price and quantity must be positive.");
        Lines.Add(new OrderLine(productName, price, quantity));
    }
}
public sealed record OrderLine(string ProductName, decimal Price, int Quantity);

namespace Shop.Application;

public interface IOrderRepository
{
    Task SaveAsync(Order order, CancellationToken ct = default);
    Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default);
}

public sealed class CreateOrderHandler(IOrderRepository repository)
{
    public async Task<Guid> HandleAsync(List<OrderLine> lines, CancellationToken ct = default)
    {
        var order = new Order();
        foreach (var line in lines)
            order.AddLine(line.ProductName, line.Price, line.Quantity);
        await repository.SaveAsync(order, ct);
        return order.Id;
    }
}
```

The walkthrough, in short:

- `Order` has private setters, so no outside code can break its state.
- `Total` is computed, not stored, so it can never go out of sync.
- `AddLine` checks the rules first. A bad price throws fast, before I save anything.
- `IOrderRepository` says "save an order", not "run this SQL". My Application layer does not know which database sits behind it.
- `CreateOrderHandler` takes the repository in its constructor (dependency injection).

> 💡 **Why this matters:** my business rules are the most valuable part of the app. The database is a detail. The web framework is a detail. Details change. Rules stay.

## What can go wrong

- **Leaky domain:** I put SQL code in the Domain "to save time". Later the database changes, and the Domain breaks.
- **Fat controller:** my controller checks prices and stock. The same rule lives in two places, and they drift apart.
- **Anemic model:** my Order has only getters and setters, and all rules live in services. One service forgets a rule, and bad data enters the database.
- **Circular dependency:** Domain references Infrastructure. The build fails — .NET rejects circular project references. A circular reference is a design error, not a warning I can ignore.

## When to use it

| Situation | My call |
|---|---|
| Tiny demo, 2 endpoints, throwaway code | One layer. I do not build 4 layers for a weekend demo. |
| Small API that may grow | Classic 3 layers: API, Service, Data. |
| Real product with real rules and a long life | Clean Architecture: Domain, Application, Infrastructure, API. |
| A new layer with no real change behind it | I do not add it. I add a layer only when a real change hurts. |

## Try it

1. I take one controller that talks to the database and move its rules into an `Order` class.
2. I add `IOrderRepository` and a fake repository that stores orders in a `List<Order>`.
3. I write a unit test for `AddLine` with a negative price. It must throw, with no database.
4. I check my Domain project references: no EF Core, no ASP.NET Core, no database package.

> 📌 **Remember:** folders are not architecture. I check the `using` statements: if my Domain uses `Microsoft.EntityFrameworkCore`, the split is fake.

## Exit checklist

- [ ] I can name the one place where each rule lives.
- [ ] My Domain references no database, web, or email package.
- [ ] I can test the order rules with no database.
- [ ] I can swap the database without touching the Domain.

---

← Previous: [Rate Limiting](../../04-Backend-Skills/notes/06-rate-limiting.md) | [Next: CQRS →](02-cqrs.md) | [↑ Level contents](../README.md)

Official docs: [Clean Architecture — Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures)
