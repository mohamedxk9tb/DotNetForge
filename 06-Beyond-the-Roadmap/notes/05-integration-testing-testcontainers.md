# 05 — Integration Testing with Testcontainers

Testcontainers starts a real database in a Docker container for your tests, then throws it away.

## The real problem

Unit tests use fake repositories. They prove the rules work, but they do not prove the real database works. A wrong column name, a missing migration, or a query that SQL Server rejects will pass every unit test and fail in production. You need tests that hit a real database, but a shared test database is slow, dirty, and breaks when two developers run tests at the same time. Each test run needs its own fresh database.

## Options

**Option A: In-memory database.** Fast, but it is not SQL Server. It accepts queries the real database rejects, so it gives false confidence.

**Option B: Shared test database.** Real, but dirty. One test deletes data another test needs, and tests fail in random order.

**Option C: Testcontainers.** The test starts a fresh SQL Server container, runs migrations, runs the test, and deletes the container. Real database, clean state, no sharing. It needs Docker on the machine.

## Trade-offs

Use Testcontainers for tests that must touch the real database: repository tests, migration tests, and API tests that save and read data. Do not use it for pure logic tests. A price calculation does not need a database, and a container makes the test 100 times slower.

The cost is speed and setup. Starting a container takes seconds, so a suite of 200 container tests is slow. Keep the count small: test the database behavior, not every rule. And Docker must be installed, or the tests cannot run at all.

## The senior decision and why

A senior keeps the test pyramid: many fast unit tests, a few integration tests, and a handful of end-to-end tests. Testcontainers is for the middle layer only. A senior also makes each test independent: it creates its own data and cleans up after itself. No test may depend on another test's data. If the tests must run in a fixed order, the design is wrong.

## Code

```csharp
using Testcontainers.MsSql;

public sealed class ShopDbFixture : IAsyncLifetime
{
    private readonly MsSqlContainer _db = new MsSqlBuilder().Build();
    public string ConnectionString => _db.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        await _db.StartAsync();
        // Run migrations against the fresh container here.
    }

    public async ValueTask DisposeAsync() => await _db.DisposeAsync();
}

[CollectionDefinition("shop-db")]
public sealed class ShopDbCollection : ICollectionFixture<ShopDbFixture> { }

public sealed class OrderRepositoryTests(ShopDbFixture fixture) : IClassFixture<ShopDbFixture>
{
    [Fact]
    public async Task SaveAndRead_ReturnsTheSameOrder()
    {
        await using var context = new ShopDbContext(fixture.ConnectionString);
        var order = new Order();
        order.AddLine("Book", 19.99m, 1);
        await context.Orders.AddAsync(order);
        await context.SaveChangesAsync();

        var found = await context.Orders.FindAsync(order.Id);
        Assert.NotNull(found);
        Assert.Equal(19.99m, found.Total);
    }
}
```

## Line-by-line walkthrough

- `MsSqlBuilder().Build()` defines a SQL Server container. Nothing runs yet.
- `InitializeAsync` starts the container and runs migrations, so the schema is real and current.
- `DisposeAsync` deletes the container. No test data survives the run.
- `ICollectionFixture` shares one container across a test class, so you do not pay the startup cost for every single test.
- The test saves a real order and reads it back. A wrong column name or a bad mapping fails here, not in production.

## What can go wrong in production

- **Tests pass, production fails.** The container runs a different SQL Server version than production. Pin the image version.
- **Slow suite.** Every test class starts its own container, and the suite takes 20 minutes. Share one container per class, not per test.
- **Tests depend on each other.** Test B reads data from test A. Run them alone and they fail. Each test must create its own data.
- **Docker missing on CI.** Tests pass locally and fail in the pipeline because the runner has no Docker. The pipeline must install Docker first.
- **Ports clash.** Two containers try to use the same port. Let Testcontainers pick a random port, never hard-code one.

## How to debug it

If the container never starts, check Docker first: is Docker running, and does `docker ps` work? If the container starts but the test cannot connect, read the connection string Testcontainers gives you — do not guess the port. If a test fails only when run with others, it is sharing state: look for data it reads but never creates. Run the failing test alone. If it passes alone, the problem is order, not the test.

## How a senior would review this in a PR

- Is this test worth a container? A pure logic test should be a unit test, not an integration test.
- Does each test create its own data? A test that reads another test's data is broken.
- Is the image version pinned? `latest` today is not `latest` next month.
- Is the container shared per class? One container per test is slow for no reason.
- Does the test clean up? A container left running after the suite wastes resources.
- Do these tests run in CI? A test that only runs on one laptop is decoration.

## Common mistakes

1. **Using the in-memory provider for database tests.** It hides real SQL errors.
2. **Sharing data between tests.** Each test creates its own data, every time.
3. **One container per test.** Slow and pointless. Share per class.
4. **Using `latest` for the image.** Pin the version so CI and local runs match production.
5. **Testing logic with a container.** Logic belongs in fast unit tests. The container proves the database works.

---

← Previous: [Azure Deployment Basics](04-azure-deployment-basics.md) | [Next: Refresh Token Rotation →](06-refresh-token-rotation.md) | [↑ Appendix contents](../README.md)
