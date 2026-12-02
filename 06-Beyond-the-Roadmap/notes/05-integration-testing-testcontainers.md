# 05 — Integration Testing with Testcontainers

**TL;DR:** Testcontainers starts a real database in a Docker container for my tests, then throws it away.
Unit tests prove the rules. These tests prove the real database works.

## The problem I hit

My unit tests use fake repositories. They prove the rules work, but they do not prove the real database works. A wrong column name or a query that SQL Server rejects will pass every unit test and fail in production. I need tests that hit a real database, but a shared test database is slow and dirty. Each test run needs its own fresh database.

> ⚠️ **Watch out:** the in-memory provider is not SQL Server. It accepts queries the real database rejects, so it gives false confidence. I never use it for a database test.

## How it works

The test starts a fresh SQL Server container, runs migrations, runs the test, and deletes the container. Real database, clean state, no sharing. It needs Docker on the machine.

```csharp
using Microsoft.EntityFrameworkCore;
using Testcontainers.MsSql;

// The context takes DbContextOptions, not a raw connection string.
// That is how AddDbContext builds it in the real app too.
public sealed class ShopDbContext(DbContextOptions<ShopDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // A real database rule: a negative price must fail in the database, not only in C#.
        // I add it with a migration: dotnet ef migrations add AddPriceCheck
        modelBuilder.Entity<Product>()
            .ToTable(t => t.HasCheckConstraint("CK_Product_Price_Positive", "[Price] >= 0"));
    }
}

// One container per test class, shared with IClassFixture. No collection definition:
// a collection no test class uses is dead code.
public sealed class ShopDbFixture : IAsyncLifetime
{
    // Pinned image, never latest: latest today is not latest next month.
    private readonly MsSqlContainer _db = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-CU12-ubuntu-20.04")
        .Build();

    public string ConnectionString => _db.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        await _db.StartAsync();
        await using var context = CreateContext();
        await context.Database.MigrateAsync(); // real migrations, against the fresh container
    }

    public ShopDbContext CreateContext()
        => new(new DbContextOptionsBuilder<ShopDbContext>()
            .UseSqlServer(ConnectionString).Options);

    public async ValueTask DisposeAsync() => await _db.DisposeAsync();
}

public sealed class OrderRepositoryTests(ShopDbFixture fixture) : IClassFixture<ShopDbFixture>
{
    [Fact]
    public async Task SaveAndRead_ReturnsTheSameOrder()
    {
        await using var context = fixture.CreateContext();
        var order = new Order();
        order.AddLine("Book", 19.99m, 1);
        await context.Orders.AddAsync(order);
        await context.SaveChangesAsync();

        // I load the lines with the order. Without Include, Lines is empty here.
        var found = await context.Orders
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == order.Id);
        Assert.NotNull(found);
        Assert.Equal(19.99m, found.Total);
        Assert.Single(found.Lines);
    }
}
```

The walkthrough, in short:

- `MsSqlBuilder().WithImage(...)` pins the SQL Server version. The container must match production.
- `InitializeAsync` starts the container and runs `MigrateAsync()`, so the schema is real and current. A comment that says "run migrations here" is not a migration.
- `IClassFixture<ShopDbFixture>` shares one container across one test class. One container per test is slow for no reason.
- `CreateContext()` builds the context from `DbContextOptions`. The context never takes a raw string.
- `.Include(o => o.Lines)` loads the lines with the order. Without it, `found.Total` is 0.

> 💡 **Why this matters:** a wrong column name or a bad mapping fails here, in a test, not in production at 3 AM.

## What can go wrong

- **Tests pass, production fails.** The container runs a different SQL Server version than production. I pin the image version.

## When to use it

| Situation | My call |
|---|---|
| Pure logic: a price calculation | Unit test. No container. |
| Repository, migration, or API test that saves and reads data | Testcontainers, few of them. |
| 200 container tests | Too many. I test the database behavior, not every rule. |
| No Docker on the machine | I cannot run these tests at all. I install Docker first. |

## Try it

1. I check Docker is running: `docker ps`.
2. I add a fixture that starts one SQL Server container per test class and runs `MigrateAsync()`.
3. I write a test that saves an order and reads it back, with `.Include(o => o.Lines)`.
4. I write a test that saves a product with a negative price and checks that the database rejects it (the check constraint from this note).
5. I run the suite twice in a row. Both runs must pass, in any order.

> 📌 **Remember:** each test creates its own data and cleans up after itself. If my tests must run in a fixed order, the design is wrong.

## Exit checklist

- [ ] Tests run against a real SQL Server container, not the in-memory provider.
- [ ] The image version is pinned, not `latest`.
- [ ] One container is shared per test class, via `IClassFixture`.
- [ ] Each test creates its own data and does not read another test's data.

---

← Previous: [Azure Deployment Basics](04-azure-deployment-basics.md) | [Next: Refresh Token Rotation →](06-refresh-token-rotation.md) | [↑ Appendix contents](../README.md)

Official docs: [Testcontainers for .NET — testcontainers.com](https://dotnet.testcontainers.org/)
