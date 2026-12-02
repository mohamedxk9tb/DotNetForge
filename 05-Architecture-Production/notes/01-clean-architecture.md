# 01 — Clean Architecture

## TL;DR

I keep my business rules in the center, and the database, the web framework, and email on the outside — one rule: the Domain must not know about SQL, HTTP, or email.

## The problem I hit

I built a small shop API. My controller talked to the database, sent emails, and checked prices. It worked.

Six months later, my boss said: "Change the database to PostgreSQL." Database code lived in 20 places. Then: "Add a new payment provider." I changed order code in 5 places, forgot one — customers paid, no order saved.

A small change breaks many places, and a test needs a real database and email server — I cannot test one rule alone.

> ⚠️ **Watch out:** if I copy a price check into the controller "just for now", it lives in two places within a week, and the two copies drift apart.

## How it works

I split the code into four layers — API, Application, Domain, Infrastructure. Dependencies point inward, never outward.

```mermaid
flowchart LR
    Api --> Application
    Application --> Domain
    Infrastructure --> Application
```

![Clean Architecture layers](../../assets/clean-architecture.svg)

Read the diagram: the center box is the Domain — entities and rules, no database, no HTTP. Around it sits the Application — use cases, repository interfaces. The outer ring is Infrastructure: database, email, files. The API sits outside and calls inward; every arrow points inward — the Domain never points out. In the capstone, one project holds four folders, not four projects: Models is my Domain, Services is my Application, Data is my Infrastructure, Api is my API.

```csharp
namespace Shop.Domain;

public sealed class Order
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    private readonly List<OrderLine> _lines = new();
    public IReadOnlyList<OrderLine> Lines => _lines.AsReadOnly();
    public decimal Total => _lines.Sum(l => l.Price * l.Quantity);

    public void AddLine(string productName, decimal price, int quantity)
    {
        if (string.IsNullOrWhiteSpace(productName))
            throw new ArgumentException("Product name is required.", nameof(productName));
        if (price <= 0 || quantity <= 0)
            throw new ArgumentException("Price and quantity must be positive.");
        _lines.Add(new OrderLine(productName, price, quantity));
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

The outer two layers live in the capstone.

The walkthrough:

- `Order` keeps its list private and shows `IReadOnlyList`, so outside code adds a line only through `AddLine`.
- `Total` is computed, not stored, so it never goes stale.
- `AddLine` checks the rules first. A bad price throws fast, before I save anything.
- `IOrderRepository` says "save an order", not "run this SQL", so my Application layer never learns the database behind it.
- `CreateOrderHandler` takes the repository in its constructor.

### Domain Order vs database row

My Domain `Order` is not my database row. The database has an `OrderEntity` in Infrastructure: an `Id` column, flat line rows, and EF Core types. My repository converts in one place: it reads the entity, builds a Domain `Order` with `AddLine`, and on save writes it back — so a database change touches one file. If the Domain `Order` were the entity, every database change would rewrite the rules. Task 1 teaches the four-project solution; its stretch builds this repository.

> 💡 **Why this matters:** my business rules are the most valuable part of the app; the database and the web framework are details. Details change. Rules stay.

## What can go wrong

- **Leaky domain:** I put SQL code in the Domain "to save time"; later the database changes and the Domain breaks.
- **Fat controller:** my controller checks prices and stock, so one rule lives in two places and drifts apart.
- **Anemic model:** my Order has only getters and setters, rules live in services, and one service forgets a rule — bad data gets in.
- **Circular dependency:** Domain references Infrastructure, and the build fails — .NET rejects circular project references. That is a design error, not a warning I can ignore.

## When to use it

| Situation | My call |
|---|---|
| Tiny demo, 2 endpoints, throwaway code | One layer — no 4 layers for a weekend demo. |
| Small API that may grow | Classic 3 layers: API, Service, Data — the Service holds the rules, the API stays thin. |
| Real product, real rules, long life | Clean Architecture: Domain, Application, Infrastructure, API. |
| A new layer with no real change behind it | I add a layer only when a change hurts. |

## Try it

1. I take one controller that talks to the database and move its rules into `Order`.
2. I add `IOrderRepository` and a fake repository storing orders in a `List<Order>`.
3. After note 03 (Testing with xUnit), I write a unit test: `AddLine` with a negative price must throw, with no database.
4. I check my Domain references: no EF Core, no ASP.NET Core, no database package.

> 📌 **Remember:** folders are not architecture. I check the `using`s: if my Domain uses `Microsoft.EntityFrameworkCore`, the split is fake.

## Exit checklist

- [ ] I can name the one place each rule lives.
- [ ] My Domain references no database, web, or email package.
- [ ] I can test the order rules database-free.
- [ ] I can swap the database without touching the Domain.

---

← Previous: [Rate Limiting](../../04-Backend-Skills/notes/06-rate-limiting.md) | [Next: CQRS →](02-cqrs.md) | [↑ Level contents](../README.md)

Official docs: [Clean Architecture — Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures)

Task: [task1.md](../tasks/task1.md) | Example: [01-clean-architecture.cs](../examples/01-clean-architecture.cs)
