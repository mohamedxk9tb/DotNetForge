// Auth-store API pagination-overflow test.
// I run the real API in memory (WebApplicationFactory), so this test
// never touches a running server. The factory runs with the "Testing"
// environment.
// NOTE: this file does NOT compile yet on its own. It needs
// `public partial class Program` at the end of
// 04-Backend-Skills/projects/auth-store-api/Program.cs (another worker
// adds that line). Without it, the top-level Program class is internal
// and WebApplicationFactory cannot see the entry point.
// The API throws at startup without a JWT secret and demo users, so
// the factory supplies test-only values as process environment
// variables — no real secret, and nothing is written to User Secrets
// or any config file.
// GET /products needs no login, so this test sends no token.
// Run: dotnet test (from the repo root or from the tests folder).

extern alias AuthStoreApi;

using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

public sealed class AuthStoreApiFactory : WebApplicationFactory<AuthStoreApi::Program>
{
    public AuthStoreApiFactory()
    {
        // Test-only config, as process environment variables: the API
        // reads Jwt:Key and the demo users at startup, before any
        // ConfigureWebHost callback runs — so in-memory config added
        // in ConfigureWebHost arrives too late and the app throws.
        // CreateBuilder reads environment variables, so these land in
        // time. These values never leave this test run.
        Environment.SetEnvironmentVariable("Jwt__Key", "test-only-secret-that-is-long-enough-123456");
        Environment.SetEnvironmentVariable("DemoUsers__Admin__UserName", "admin");
        Environment.SetEnvironmentVariable("DemoUsers__Admin__Password", "Admin-Pass-123");
        Environment.SetEnvironmentVariable("DemoUsers__Sara__UserName", "sara");
        Environment.SetEnvironmentVariable("DemoUsers__Sara__Password", "Sara-Pass-123");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        // WebApplicationFactory looks for a folder named after the API
        // assembly ("AuthStoreApi") next to the solution file. My API
        // lives in 04-Backend-Skills/projects/auth-store-api instead,
        // so without this the factory tries <repo>/AuthStoreApi, which
        // does not exist, and the host crashes before the first test
        // runs. I point it at the real project folder: from the test
        // output folder, five levels up is the repo root (net10.0 ->
        // Debug -> bin -> DotNetForge.Tests -> tests). Same pattern as
        // StoreApiFactory.
        var repoRoot = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        builder.UseContentRoot(Path.Combine(
            repoRoot, "04-Backend-Skills", "projects", "auth-store-api"));
    }
}

public sealed class AuthStoreApiTests : IClassFixture<AuthStoreApiFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _client;

    public AuthStoreApiTests(AuthStoreApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetProducts_HugePage_ReturnsEmptyPage_NotPageOneRows()
    {
        // page=42949674 makes (page - 1) * pageSize wrap to a
        // negative offset (-2147483646), and a wrapped offset used
        // to return page 1's rows again. Past the last row I get an
        // empty page with the page I asked for. The API seeds exactly
        // 3 demo products, so the old code would return all 3 here.
        var page = await _client.GetFromJsonAsync<ProductPagedJson>("/products?page=42949674&pageSize=50", JsonOptions);

        Assert.NotNull(page);
        Assert.Empty(page.Items);
        Assert.Equal(3, page.TotalCount);
        Assert.Equal(42949674, page.Page);
        Assert.Equal(50, page.PageSize);
    }

    public sealed record ProductJson(int Id, string Name, decimal Price);
    public sealed record ProductPagedJson(List<ProductJson> Items, int TotalCount, int Page, int PageSize);
}
