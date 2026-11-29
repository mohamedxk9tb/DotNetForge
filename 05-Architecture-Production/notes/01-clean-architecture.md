# 01 — Clean Architecture

Clean Architecture: keep business rules in the center, and keep frameworks on the outside.

## The real problem

You build a small shop API. The controller talks to the database directly. It also sends emails and checks prices. It works.

Six months later, the boss says: "Change the database to PostgreSQL." Database code is in 20 places. Then: "Add a new payment provider." You change order code in 5 places and forget one. Orders break. Customers pay, but no order is saved.

This is a big ball of mud. A small change breaks many places. A test needs a real database and a real email server. You cannot test one small rule alone.

## Options

**Option A: One layer, everything together.** Controllers call the database. Fast to start, good for a tiny demo. Bad when the app grows. Hard to test and hard to change.

**Option B: Classic 3 layers — API, Service, Data.** Better than A. The controller calls a service, and the service calls the database. But the service often still knows too much about the database, and rules leak into the data layer.

**Option C: Clean Architecture — Domain, Application, Infrastructure, API.** The Domain is the center, with only business rules. The Application layer has use cases like "Create order". Infrastructure has the database, email, and payment code. API has controllers. Dependencies point inward, never outward.

## Trade-offs

Clean Architecture costs more files and more thinking at the start. For a tiny app with 2 endpoints, it is over-engineering. Do not use it for a weekend demo.

Use YAGNI: You Are Not Going to Need It. Do not build 4 layers if the app will stay small. Add a layer only when a real change hurts. But when the app has real rules and a long life, the cost pays off: you can change the database without touching the rules, and test the rules without a database.

## The senior decision and why

A senior picks Option C for a real product, and A or B for a small demo. The business rules are the most valuable part. The database is a detail. The web framework is a detail. Details change. Rules stay.

If the Domain is clean, you can swap a detail in one day. If it is mixed with details, a swap takes weeks. The rule is simple: the Domain must not know about SQL, HTTP, or email.

## Code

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

Folders: `Shop.Domain` (rules only), `Shop.Application` (use cases), `Shop.Infrastructure` (database only), `Shop.Api` (web only).

## Line-by-line walkthrough

- `Order` has private setters, so no one outside can break its state.
- `Total` is computed, not stored, so it can never go out of sync.
- `AddLine` checks the rules first. A bad price throws fast, before saving.
- `IOrderRepository` says "save an order", not "run this SQL". The Application does not know which database is behind it.
- `CreateOrderHandler` takes the repository in the constructor. This is dependency injection.
- Direction: Api depends on Application, Application on Domain, Infrastructure on Application. Nothing depends outward.

## What can go wrong in production

- **Leaky domain:** SQL code in the Domain to "save time". Later the database changes, and the Domain breaks.
- **Fat controller:** the controller checks prices and stock. The same rule lives in two places, and they drift apart.
- **Anemic model:** Order has only getters and setters, and all rules live in services. One service forgets a rule, and bad data enters the database.
- **Too many layers:** a one-line change touches 6 files, so developers stop following the design.
- **Circular dependency:** Domain references Infrastructure. The build works, but the design is dead.

## How to debug it

Ask first: is it a rule bug, a use case bug, or a database bug? If the total is wrong, look at the Domain and write a unit test for `AddLine` with no database. If the order is built right but not saved, look at the Infrastructure repository and check the connection string. If the API returns 500, check the controller input and the first exception in the logs, not the last one. Swap the real repository for a fake one: if the bug disappears, it is in Infrastructure, not in the rules.

## How a senior would review this in a PR

- Does the Domain reference any database, web, or email package? It must not.
- Does the controller contain business rules? It must not. It only maps HTTP to a use case.
- Is there one place for each rule? If the price rule appears in two files, ask for one place.
- Are names honest? `CreateOrderHandler` is honest. `OrderManager` is vague.
- Does the PR add a new layer without a real reason? Ask what change it protects us from.

## Common mistakes

1. **EF Core entities in the Domain.** Map between Domain models and database entities in Infrastructure.
2. **Making everything an interface.** An interface is useful at a boundary, like a repository. It is noise for a simple value object.
3. **Copying the same model in 4 layers.** You need a Domain model and maybe a small API DTO, not 4 copies.
4. **Skipping the Application layer.** Controllers call repositories directly, and use case logic spreads into controllers.
5. **Thinking folders equal architecture.** Check the `using` statements: if Domain uses `Microsoft.EntityFrameworkCore`, it is wrong.

---

← Previous: [Rate Limiting](../../04-Backend-Skills/notes/06-rate-limiting.md) | [Next: CQRS →](02-cqrs.md) | [↑ Level contents](../README.md)
