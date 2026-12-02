# Level 5 Exam — Architecture and Production

Answer all 11 questions. Multiple choice: pick one answer. Code reading: read the code, then answer. Design questions: explain your decision and the trade-off.

## Multiple Choice

### Q1. Where should the price rule for an order live in Clean Architecture?

A. In the controller, so the API can reject a bad price fast.
B. In the Domain model, so every use case follows the same rule.
C. In the database, as a stored procedure, so no code can break it.
D. In the front-end, so the user sees the error before sending the request.

### Q2. In CQRS, what is the rule for a Query handler?

A. A Query can change data if the change is small.
B. A Query must never change data. It only reads.
C. A Query should return the full database entity, not a DTO.
D. A Query must always use a separate database.

### Q3. A unit test for a price calculator takes 2 seconds and calls a real payment API. What is wrong?

A. Nothing. Slow tests are fine if they are correct.
B. It is not a unit test. A unit test should be fast and have no real dependencies.
C. The test should use `[Theory]` instead of `[Fact]`.
D. The test should run only on the build server.

### Q4. You deploy `shop-api:latest` to production. A bug appears and you need to roll back. What is the problem?

A. `latest` is always the newest version, so rollback is automatic.
B. You cannot tell which version `latest` was, so you cannot name the version to roll back to.
C. Docker does not allow rollback.
D. The problem is the port, not the tag.

## Code Reading

### Q5. Read this code. What is the bug?

```csharp
public decimal Total(List<OrderLine> lines)
{
    decimal total = 0;
    foreach (var line in lines)
    {
        total += line.Price * line.Quantity;
    }
    return total;
}

public List<string> GetCustomerNames(List<int> ids, Func<int, string> loadOne)
{
    var names = new List<string>();
    foreach (var id in ids)
    {
        names.Add(loadOne(id));
    }
    return names;
}
```

The `Total` method is fine. What is wrong with `GetCustomerNames`, and how would you fix it?

### Q6. Read this test. What does it prove, and what is missing?

```csharp
[Fact]
public void TotalWithDiscount_ReturnsFullPrice()
{
    var result = PriceCalculator.TotalWithDiscount(100, 2, 0);
    Assert.Equal(200, result);
}
```

### Q7. Read this Dockerfile. What is wrong with it?

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0
WORKDIR /src
COPY . ./
RUN dotnet publish -c Release -o /app/publish
WORKDIR /app/publish
ENTRYPOINT ["dotnet", "ShopApi.dll"]
```

## Design / Trade-off

### Q8. A team wants Full CQRS with separate read and write databases for a small shop API with 3 endpoints and 100 users a day. The options are: **Option A** — one model for reads and writes (classic CRUD); **Option B** — CQRS Lite, separate Command and Query handlers on one database; **Option C** — Full CQRS with separate read and write databases. What would you recommend, and why? What would change your mind?

### Q9. Your product list endpoint is slow in production. It returns all 50,000 products with no paging. List the steps you would take, in order, to find and fix the problem. What would you measure first, and what would you NOT do first?

### Q10. You are about to deploy a shop API that takes payments on a Friday evening. Your checklist has 3 failing items: no tested backup, the developer exception page is still on in production, and the release has no version tag. What do you do, and why? What is the smallest safe next step?

### Q11. Look at the CQRS diagram in note 02. My dashboard needs the order total and the customer name for one screen. Which path in the diagram serves it, and what does that path read? What must the handler on that path never do, and why?
