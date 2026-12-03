// Todo API pagination-overflow test.
// I run the real API in memory (WebApplicationFactory), so this test
// never touches a running server. The factory runs with the "Testing"
// environment, and the in-memory store starts empty: one fresh factory
// per class, one fresh store per host.
// NOTE: this file does NOT compile yet on its own. It needs
// `public partial class Program` at the end of
// 02-ASPNET-Core/projects/todo-api/Program.cs (another worker adds
// that line). Without it, the top-level Program class is internal and
// WebApplicationFactory cannot see the entry point.
// Run: dotnet test (from the repo root or from the tests folder).

extern alias TodoApi;

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

public sealed class TodoApiFactory : WebApplicationFactory<TodoApi::Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        // WebApplicationFactory looks for a folder named after the API
        // assembly ("TodoApi") next to the solution file. My API lives
        // in 02-ASPNET-Core/projects/todo-api instead, so without this
        // the factory tries <repo>/TodoApi, which does not exist, and
        // the host crashes before the first test runs. I point it at the
        // real project folder: from the test output folder, five levels
        // up is the repo root (net10.0 -> Debug -> bin ->
        // DotNetForge.Tests -> tests). Same pattern as StoreApiFactory.
        var repoRoot = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        builder.UseContentRoot(Path.Combine(
            repoRoot, "02-ASPNET-Core", "projects", "todo-api"));
    }
}

public sealed class TodoApiTests : IClassFixture<TodoApiFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _client;

    public TodoApiTests(TodoApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetTodos_HugePage_ReturnsEmptyPage_NotPageOneRows()
    {
        // I seed one todo first: with an empty store the buggy code
        // returns an empty page too, so the test would pass either
        // way. page=42949674 makes (page - 1) * pageSize wrap to a
        // negative offset (-2147483646), and a wrapped offset used
        // to return page 1's rows again. Past the last row I get an
        // empty page with the page I asked for.
        var created = await _client.PostAsJsonAsync("/api/v1/todos",
            new { Title = "Overflow seed" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var page = await _client.GetFromJsonAsync<TodoPagedJson>("/api/v1/todos?page=42949674&pageSize=50", JsonOptions);

        Assert.NotNull(page);
        Assert.Empty(page.Items);
        Assert.Equal(1, page.Total);
        Assert.Equal(42949674, page.Page);
        Assert.Equal(50, page.PageSize);
    }

    public sealed record TodoJson(Guid Id, string Title, bool IsDone, DateTime CreatedAt);
    public sealed record TodoPagedJson(List<TodoJson> Items, int Total, int Page, int PageSize);
}
