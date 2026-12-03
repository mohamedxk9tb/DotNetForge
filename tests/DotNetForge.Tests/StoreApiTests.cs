// Store API integration tests.
// I run the real API in memory (WebApplicationFactory) against a
// throwaway SQLite file, so a test never touches the real store.db.
// The factory runs with the "Testing" environment, so Program.cs
// skips its dev-only migrate-and-seed step; the fixture below runs
// MigrateAsync + SeedAsync itself on the temp file.
// Run: dotnet test (from the repo root or from this folder).

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public sealed class StoreApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath =
        Path.Combine(Path.GetTempPath(), $"dotnetforge-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        // WebApplicationFactory looks for a folder named after the API
        // assembly ("StoreApi") next to the solution file. My API lives
        // in 03-EF-Core-Data/projects/store-api instead, so without this
        // the factory tries <repo>/StoreApi, which does not exist, and
        // the host crashes before the first test runs. I point it at the
        // real project folder: from the test output folder, five levels
        // up is the repo root (net10.0 -> Debug -> bin ->
        // DotNetForge.Tests -> tests).
        var repoRoot = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        builder.UseContentRoot(Path.Combine(
            repoRoot, "03-EF-Core-Data", "projects", "store-api"));

        builder.ConfigureServices(services =>
        {
            // Swap the real SQLite file for a temp file, only for tests.
            var descriptor = services.Single(
                d => d.ServiceType == typeof(DbContextOptions<StoreDbContext>));
            services.Remove(descriptor);
            services.AddDbContext<StoreDbContext>(options =>
                options.UseSqlite($"Data Source={_dbPath}"));
        });
    }

    public async Task SeedAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<StoreDbContext>();
        // Fresh database for every test: I delete it, rebuild it from
        // migrations, and seed it again, so no test ever sees rows
        // another test created. Without this, a test that creates a
        // product changes the total the next test counts.
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();
        await SeedData.SeedAsync(db);
    }

    public async Task<Order?> FirstOrderAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<StoreDbContext>();
        return await db.Orders.OrderBy(o => o.Id).FirstOrDefaultAsync();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && File.Exists(_dbPath))
        {
            File.Delete(_dbPath);
        }
    }
}

public sealed class StoreApiTests : IClassFixture<StoreApiFactory>, IAsyncLifetime
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly StoreApiFactory _factory;
    private readonly HttpClient _client;

    public StoreApiTests(StoreApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public async Task InitializeAsync() => await _factory.SeedAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    // Seeded product 1 is "Phone Stand", price 19.99, stock 50,
    // in category 1 ("Electronics"). See SeedData.SeedAsync.
    [Fact]
    public async Task PostProduct_WithNegativePrice_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/products",
            new { name = "Bad", price = -5m, stock = 1, categoryId = 1 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetProduct_Missing_Returns404()
    {
        var response = await _client.GetAsync("/products/99999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task PostProduct_ReturnsRealCategoryName()
    {
        var response = await _client.PostAsJsonAsync("/products",
            new { name = "Headphones", price = 59.99m, stock = 30, categoryId = 1 });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var product = await response.Content.ReadFromJsonAsync<ProductJson>(JsonOptions);
        Assert.NotNull(product);
        Assert.Equal("Electronics", product.CategoryName);
    }

    [Fact]
    public async Task GetProducts_ReturnsPagedResultWithTotalCount()
    {
        // The database is reset before every test (see
        // StoreApiFactory.SeedAsync), so the total is exactly the
        // 8 seeded products — no test can leak rows into this one.
        var page = await _client.GetFromJsonAsync<PagedJson>("/products?page=1&pageSize=5", JsonOptions);

        Assert.NotNull(page);
        Assert.Equal(8, page.TotalCount);
        Assert.Equal(5, page.Items.Count);
        Assert.Equal(1, page.Page);
    }

    [Fact]
    public async Task GetProducts_HugePage_ReturnsEmptyPage_NotPageOneRows()
    {
        // page=42949674 makes (page - 1) * pageSize wrap to a
        // negative offset (-2147483646), and a wrapped offset used
        // to return page 1's rows again. Past the last row I get an
        // empty page with the page I asked for. The API seeds exactly
        // 8 demo products, so the old code would return all 8 here.
        var page = await _client.GetFromJsonAsync<PagedJson>("/products?page=42949674&pageSize=50", JsonOptions);

        Assert.NotNull(page);
        Assert.Empty(page.Items);
        Assert.Equal(8, page.TotalCount);
        Assert.Equal(42949674, page.Page);
        Assert.Equal(50, page.PageSize);
    }

    [Fact]
    public async Task Purchase_DecrementsStock_AndKeepsPriceSnapshot()
    {
        var before = await _client.GetFromJsonAsync<ProductJson>("/products/1", JsonOptions);
        Assert.NotNull(before);

        var response = await _client.PostAsJsonAsync("/products/1/purchase",
            new { quantity = 2 });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var product = await _client.GetFromJsonAsync<ProductJson>("/products/1", JsonOptions);
        Assert.NotNull(product);
        Assert.Equal(before.Stock - 2, product.Stock);

        // The order keeps the price and name from the moment of
        // purchase, even if the product price changes later.
        var order = await _factory.FirstOrderAsync();
        Assert.NotNull(order);
        Assert.Equal(19.99m, order.UnitPrice);
        Assert.Equal("Phone Stand", order.ProductName);
        Assert.Equal(2, order.Quantity);
    }

    [Fact]
    public async Task Purchase_WhenNotEnoughStock_Returns400_AndStockUnchanged()
    {
        var before = await _client.GetFromJsonAsync<ProductJson>("/products/1", JsonOptions);
        Assert.NotNull(before);

        var response = await _client.PostAsJsonAsync("/products/1/purchase",
            new { quantity = 10000 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var product = await _client.GetFromJsonAsync<ProductJson>("/products/1", JsonOptions);
        Assert.NotNull(product);
        Assert.Equal(before.Stock, product.Stock);
    }

    public sealed record ProductJson(int Id, string Name, decimal Price, int Stock, string CategoryName);
    public sealed record PagedJson(List<ProductJson> Items, int TotalCount, int Page, int PageSize);
}

// Unit tests for the pure price math in Pricing.cs.
// No database, no HTTP: just the logic.
public sealed class PricingTests
{
    [Fact]
    public void LineTotal_MultipliesPriceByQuantity()
    {
        Assert.Equal(39.98m, Pricing.LineTotal(19.99m, 2));
    }

    [Fact]
    public void ApplyDiscount_Under200_NoDiscount()
    {
        Assert.Equal(199.99m, Pricing.ApplyDiscount(199.99m));
    }

    [Fact]
    public void ApplyDiscount_At200_TenPercentOff()
    {
        Assert.Equal(180m, Pricing.ApplyDiscount(200m));
    }
}
