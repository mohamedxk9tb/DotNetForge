extern alias EcommerceApi;

using ShopDbContext = EcommerceApi::EcommerceApi.Data.ShopDbContext;
using EcommerceProduct = EcommerceApi::EcommerceApi.Models.Product;
using EcommerceProgram = EcommerceApi::Program;

// Ecommerce API integration tests (Level 5 capstone).
// I run the real API in memory (WebApplicationFactory) against a
// throwaway SQLite file, so a test never touches the real shop.db.
// The factory runs with the "Testing" environment, so Program.cs
// skips its dev-only migrate-and-seed step; the fixture below runs
// MigrateAsync + SeedAsync itself on the temp file, so every test
// runs against the real migration, not a schema built by EnsureCreated.
// Test users are minted JWTs, not demo logins: the factory sets a
// known test signing key (Jwt:Key) in memory, so I can mint a token
// for any "sub" — alice, bob, admin — without weakening the real
// login. Only the password tests go through /auth/login itself.
// Run: dotnet test (from the repo root or from this folder).
// Note: both the store-api and the ecommerce-api define a global
// "Program" type, so this project references the ecommerce-api with
// the extern alias "EcommerceApi" (see DotNetForge.Tests.csproj):
// without the alias the two Programs are ambiguous (CS0433) and
// even the existing StoreApiTests stop compiling.

using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Xunit;

public sealed class EcommerceApiFactory : WebApplicationFactory<EcommerceProgram>
{
    // Test-only signing key and demo passwords, set in memory for the
    // factory app. They never touch a real config file.
    public const string TestJwtKey = "test-signing-key-0123456789abcdef-0123456789abcdef";
    public const string TestAdminPassword = "test-admin-pass-123";
    public const string TestCustomerPassword = "test-customer-pass-123";

    private readonly string _dbPath =
        Path.Combine(Path.GetTempPath(), $"dotnetforge-ecommerce-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        // WebApplicationFactory looks for a folder named after the API
        // assembly ("EcommerceApi") next to the solution file. My API
        // lives in 05-Architecture-Production/projects/ecommerce-api
        // instead, so without this the factory tries <repo>/EcommerceApi,
        // which does not exist, and the host crashes before the first
        // test runs. I point it at the real project folder: from the
        // test output folder, five levels up is the repo root (net10.0
        // -> Debug -> bin -> DotNetForge.Tests -> tests).
        var repoRoot = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        builder.UseContentRoot(Path.Combine(
            repoRoot, "05-Architecture-Production", "projects", "ecommerce-api"));

        // Known test key and passwords, only for this factory app.
        // UseSetting — not ConfigureAppConfiguration alone: the app
        // reads Jwt:Key and the demo passwords in its top-level
        // statements, before the host is built, and only settings
        // applied to the builder itself are visible that early.
        // (The in-memory source below stays as a second copy, so the
        // values are also visible to anything that reads config after
        // the host is built, exactly like the sibling factories.)
        builder.UseSetting("Jwt:Key", TestJwtKey);
        builder.UseSetting("DemoAuth:AdminPassword", TestAdminPassword);
        builder.UseSetting("DemoAuth:CustomerPassword", TestCustomerPassword);
        builder.ConfigureAppConfiguration((_, cfg) => cfg.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Jwt:Key"] = TestJwtKey,
                ["DemoAuth:AdminPassword"] = TestAdminPassword,
                ["DemoAuth:CustomerPassword"] = TestCustomerPassword
            }));

        builder.ConfigureServices(services =>
        {
            // Swap the real SQLite file for a temp file, only for tests.
            var descriptor = services.Single(
                d => d.ServiceType == typeof(DbContextOptions<ShopDbContext>));
            services.Remove(descriptor);
            services.AddDbContext<ShopDbContext>(options =>
                options.UseSqlite($"Data Source={_dbPath}"));
        });
    }

    public async Task SeedAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
        await db.Database.MigrateAsync();
        if (!await db.Products.AnyAsync())
        {
            db.Products.AddRange(
                new EcommerceProduct { Name = "Keyboard", Category = "Accessories", Price = 50, Stock = 20 },
                new EcommerceProduct { Name = "Mouse", Category = "Accessories", Price = 25, Stock = 35 },
                new EcommerceProduct { Name = "Monitor", Category = "Displays", Price = 200, Stock = 8 });
            await db.SaveChangesAsync();
        }
    }

    // I mint the token myself with the factory's test key: same
    // issuer, audience, and short claim names ("sub", "role") as the
    // real login, for any caller I need — alice, bob, or an admin.
    public static string MintToken(string sub, string role)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestJwtKey));
        var token = new JwtSecurityToken(
            issuer: "DotNetForge.EcommerceApi",
            audience: "DotNetForge.EcommerceApi",
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, sub),
                new Claim("role", role)
            ],
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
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

public sealed class EcommerceApiTests : IClassFixture<EcommerceApiFactory>, IAsyncLifetime
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    // Distinct test callers: alice owns the orders in these tests,
    // bob is another customer, admin is the Admin role.
    private const string Alice = "alice";
    private const string Bob = "bob";
    private static readonly string AliceToken = EcommerceApiFactory.MintToken(Alice, "Customer");
    private static readonly string BobToken = EcommerceApiFactory.MintToken(Bob, "Customer");
    private static readonly string AdminToken = EcommerceApiFactory.MintToken("admin", "Admin");

    private readonly EcommerceApiFactory _factory;

    public EcommerceApiTests(EcommerceApiFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync() => await _factory.SeedAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private HttpClient Client(string? token = null)
    {
        var client = _factory.CreateClient();
        if (token is not null)
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    // Each test creates its own product through the admin endpoint,
    // so no two tests share stock and none can break another's count.
    private async Task<ProductJson> CreateProductAsync(string name, decimal price, int stock)
    {
        using var admin = Client(AdminToken);
        var response = await admin.PostAsJsonAsync("/products",
            new { name, category = "Test", price, stock });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var product = await response.Content.ReadFromJsonAsync<ProductJson>(JsonOptions);
        Assert.NotNull(product);
        return product;
    }

    private async Task<OrderJson> CreateOrderAsync(string token, Guid productId, int quantity)
    {
        using var client = Client(token);
        var response = await client.PostAsJsonAsync("/orders",
            new
            {
                customerName = "Test Customer",
                items = new[] { new { productId, quantity } }
            });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = await response.Content.ReadFromJsonAsync<OrderJson>(JsonOptions);
        Assert.NotNull(order);
        return order;
    }

    private async Task<ProductJson> GetProductAsync(Guid id)
    {
        using var client = Client();
        var product = await client.GetFromJsonAsync<ProductJson>($"/products/{id}", JsonOptions);
        Assert.NotNull(product);
        return product;
    }

    // (a) Ownership: a non-owner must not read, list, or cancel
    // another caller's order. A 404 — not a 403 — so the order's
    // existence never leaks.

    [Fact]
    public async Task GetOrder_AsNonOwner_Returns404()
    {
        var product = await CreateProductAsync("Owner Read", 10m, 10);
        var order = await CreateOrderAsync(AliceToken, product.Id, 1);

        using var bob = Client(BobToken);
        var response = await bob.GetAsync($"/orders/{order.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CancelOrder_AsNonOwner_Returns404_AndOrderStaysCreated()
    {
        var product = await CreateProductAsync("Owner Cancel", 10m, 10);
        var order = await CreateOrderAsync(AliceToken, product.Id, 1);

        using var bob = Client(BobToken);
        var response = await bob.PostAsync($"/orders/{order.Id}/cancel", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        // The order is untouched: still Created, stock still deducted.
        using var alice = Client(AliceToken);
        var kept = await alice.GetFromJsonAsync<OrderJson>($"/orders/{order.Id}", JsonOptions);
        Assert.NotNull(kept);
        Assert.Equal("Created", kept.Status);
        Assert.Equal(9, (await GetProductAsync(product.Id)).Stock);
    }

    [Fact]
    public async Task ListOrders_AsCustomer_DoesNotListOtherUsersOrders()
    {
        var product = await CreateProductAsync("Owner List", 10m, 10);
        var order = await CreateOrderAsync(AliceToken, product.Id, 1);

        using var bob = Client(BobToken);
        var page = await bob.GetFromJsonAsync<PagedOrdersJson>("/orders?page=1&pageSize=50", JsonOptions);

        Assert.NotNull(page);
        Assert.DoesNotContain(page.Items, o => o.Id == order.Id);
    }

    [Fact]
    public async Task ListOrders_AsAdmin_SeesAllOrders()
    {
        var product = await CreateProductAsync("Admin List", 10m, 10);
        var order = await CreateOrderAsync(AliceToken, product.Id, 1);

        using var admin = Client(AdminToken);
        var page = await admin.GetFromJsonAsync<PagedOrdersJson>("/orders?page=1&pageSize=50", JsonOptions);

        Assert.NotNull(page);
        Assert.Contains(page.Items, o => o.Id == order.Id);
    }

    [Fact]
    public async Task GetOrders_WithoutToken_Returns401()
    {
        using var anonymous = Client();
        var response = await anonymous.GetAsync("/orders");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // (b) Concurrent cancel: eight cancels race on one order. The
    // conditional transition lets exactly one win, and the stock
    // comes back exactly once — never twice, never zero times.

    [Fact]
    public async Task CancelOrder_Concurrent_StockRestoredExactlyOnce()
    {
        var product = await CreateProductAsync("Race Cancel", 5m, 10);
        var order = await CreateOrderAsync(AliceToken, product.Id, 3);
        Assert.Equal(7, (await GetProductAsync(product.Id)).Stock);

        using var alice = Client(AliceToken);
        var tasks = Enumerable.Range(0, 8)
            .Select(_ => alice.PostAsync($"/orders/{order.Id}/cancel", null))
            .ToArray();
        var responses = await Task.WhenAll(tasks);

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(7, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));

        var restored = await GetProductAsync(product.Id);
        Assert.Equal(10, restored.Stock);

        using var check = Client(AliceToken);
        var cancelled = await check.GetFromJsonAsync<OrderJson>($"/orders/{order.Id}", JsonOptions);
        Assert.NotNull(cancelled);
        Assert.Equal("Cancelled", cancelled.Status);
    }

    // (c) Password verification through the real /auth/login: a wrong
    // password of any length — short, long, or empty — is a 401,
    // never a 500, and the right password still logs in.
    // Four login calls in this class, under the 5/minute limit.

    [Fact]
    public async Task Login_WrongPassword_Short_Returns401()
    {
        using var client = Client();
        var response = await client.PostAsJsonAsync("/auth/login",
            new { username = "customer", password = "nope" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WrongPassword_Long_Returns401()
    {
        using var client = Client();
        var response = await client.PostAsJsonAsync("/auth/login",
            new { username = "customer", password = new string('x', 200) });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_EmptyPassword_Returns401()
    {
        using var client = Client();
        var response = await client.PostAsJsonAsync("/auth/login",
            new { username = "customer", password = "" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_CorrectPassword_Returns200_WithToken()
    {
        using var client = Client();
        var response = await client.PostAsJsonAsync("/auth/login",
            new { username = "customer", password = EcommerceApiFactory.TestCustomerPassword });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var login = await response.Content.ReadFromJsonAsync<LoginJson>(JsonOptions);
        Assert.NotNull(login);
        Assert.False(string.IsNullOrWhiteSpace(login.AccessToken));
        Assert.Equal("Customer", login.Role);
    }

    // (d) Pagination overflow: page=42949674 makes (page - 1) * pageSize
    // wrap to a negative offset (-2147483646), so the old code returned
    // page 1's rows again. Past the last row I get an empty page.

    [Fact]
    public async Task GetProducts_PageOverflow_ReturnsEmptyItems()
    {
        using var client = Client();
        var page = await client.GetFromJsonAsync<PagedProductsJson>(
            "/products?page=42949674&pageSize=50", JsonOptions);

        Assert.NotNull(page);
        Assert.Empty(page.Items);
        Assert.True(page.Total >= 3);
        Assert.Equal(42949674, page.Page);
        Assert.Equal(50, page.PageSize);
    }

    [Fact]
    public async Task ListOrders_PageOverflow_ReturnsEmptyItems()
    {
        var product = await CreateProductAsync("Overflow List", 10m, 10);
        await CreateOrderAsync(AliceToken, product.Id, 1);

        using var alice = Client(AliceToken);
        var page = await alice.GetFromJsonAsync<PagedOrdersJson>(
            "/orders?page=42949674&pageSize=50", JsonOptions);

        Assert.NotNull(page);
        Assert.Empty(page.Items);
        Assert.True(page.Total >= 1);
    }

    // (e) Health: /health is a real probe — with a real database
    // behind it, it answers 200 and "healthy" with database "ok".
    // The 503 side (database unreachable) I check by hand against a
    // bad connection string, not here: this factory always has a
    // real temp file to connect to.

    [Fact]
    public async Task Health_WithRealDatabase_Returns200_Healthy()
    {
        using var client = Client();
        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var health = await response.Content.ReadFromJsonAsync<HealthJson>(JsonOptions);
        Assert.NotNull(health);
        Assert.Equal("healthy", health.Status);
        Assert.Equal("ok", health.Database);
    }

    public sealed record HealthJson(string Status, string Database, string Environment, DateTimeOffset Time);
    public sealed record ProductJson(Guid Id, string Name, string Category, decimal Price, int Stock, DateTimeOffset CreatedAt);
    public sealed record OrderLineJson(Guid ProductId, string ProductName, decimal Price, int Quantity);
    public sealed record OrderJson(Guid Id, string CustomerName, string Status, decimal Total, DateTimeOffset CreatedAt, List<OrderLineJson> Lines);
    public sealed record PagedOrdersJson(List<OrderJson> Items, int Total, int Page, int PageSize);
    public sealed record PagedProductsJson(List<ProductJson> Items, int Total, int Page, int PageSize);
    public sealed record LoginJson(string AccessToken, int ExpiresInMinutes, string Role);
}
