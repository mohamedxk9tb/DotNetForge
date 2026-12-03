// SignalR order-status integration tests.
// I run the real signalr-order-status project in memory
// (WebApplicationFactory), so a test checks the real endpoints
// and the real hub, not a copy of the logic.
// Each test builds its own factory: the store is an in-memory
// singleton, so a fresh factory means a fresh store, fresh demo
// passwords, and a fresh login rate limiter — tests cannot leak
// state into each other, and no test can burn another test's
// five logins per minute.
// The demo passwords and the JWT key come from in-memory config
// in the factory, so the tests never need the gitignored
// appsettings.Development.json, and no real password is in code.
// Run: dotnet test (from the repo root or from this folder).
// On this machine `dotnet test` itself cannot run (see the
// comment in DotNetForge.Tests.csproj), so I run the tests with
// the xUnit console runner instead.

extern alias SignalRDemo;

using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.IdentityModel.Tokens;
using Xunit;

public sealed class SignalRApiFactory : WebApplicationFactory<SignalRDemo::Program>
{
    // Test-only values. The signing key must be long: the app
    // builds a SymmetricSecurityKey from it, and a short key
    // fails validation. These values never leave the tests.
    public const string JwtKey = "test-signing-key-that-is-long-enough-0123456789";
    public const string AlicePassword = "alice-test-password";
    public const string BobPassword = "bob-test-password";
    public const string AdminPassword = "admin-test-password";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        // WebApplicationFactory looks for a folder named after the API
        // assembly ("SignalR") next to the solution file. My API lives
        // in 06-Beyond-the-Roadmap/projects/signalr-order-status
        // instead, so without this the factory tries <repo>/SignalR,
        // which does not exist, and the host crashes before the first
        // test runs. I point it at the real project folder: from the
        // test output folder, five levels up is the repo root
        // (net10.0 -> Debug -> bin -> DotNetForge.Tests -> tests).
        var repoRoot = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        builder.UseContentRoot(Path.Combine(
            repoRoot, "06-Beyond-the-Roadmap", "projects", "signalr-order-status"));

        // I set the values with UseSetting, not ConfigureAppConfiguration:
        // Program.cs reads Jwt:Key and the demo passwords from
        // builder.Configuration while Main is still running, before the
        // host is built — and ConfigureAppConfiguration callbacks only
        // run at Build time, so they arrive too late for those reads.
        // UseSetting values are in the builder from the start.
        builder.UseSetting("Jwt:Key", JwtKey);
        builder.UseSetting("Jwt:Issuer", "DotNetForge.SignalRDemo");
        builder.UseSetting("Jwt:Audience", "DotNetForge.SignalRDemo");
        builder.UseSetting("DemoAuth:AlicePassword", AlicePassword);
        builder.UseSetting("DemoAuth:BobPassword", BobPassword);
        builder.UseSetting("DemoAuth:AdminPassword", AdminPassword);
    }
}

public sealed class SignalRApiTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    // I mint the token myself with the factory's known test key,
    // instead of calling /auth/login: the ship tests need a token
    // but must not spend the login rate limiter's five tries a minute,
    // and the login tests below check the real login on their own.
    // The token carries the same short names the app expects:
    // "sub" for the user id and "role" for the role.
    private static string MintToken(string userName, string role)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SignalRApiFactory.JwtKey));
        var token = new JwtSecurityToken(
            issuer: "DotNetForge.SignalRDemo",
            audience: "DotNetForge.SignalRDemo",
            claims: new[]
            {
                new Claim("sub", userName),
                new Claim("role", role)
            },
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static HttpClient ClientFor(SignalRApiFactory factory, string userName, string role)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", MintToken(userName, role));
        return client;
    }

    // Two ships for the same Created order, sent at the same instant:
    // exactly one must win with 200 and the other must get 409, and
    // the order must end Shipped. With the old check-then-act code
    // both requests could read "Created" before either one saved
    // "Shipped", so both returned 200 and the notification went out
    // twice. TrySetStatus makes the check and the change one atomic
    // step, so the second ship always loses.
    [Fact]
    public async Task Ship_TwoParallelRequests_ExactlyOne200AndOne409_OrderEndsShipped()
    {
        using var factory = new SignalRApiFactory();
        using var client = ClientFor(factory, "alice", "Customer");

        var first = client.PostAsync("/orders/order-1/ship", null);
        var second = client.PostAsync("/orders/order-1/ship", null);
        var responses = await Task.WhenAll(first, second);

        var codes = responses.Select(r => r.StatusCode).ToList();
        Assert.Equal(2, codes.Count);
        Assert.Contains(HttpStatusCode.OK, codes);
        Assert.Contains(HttpStatusCode.Conflict, codes);

        var order = await client.GetFromJsonAsync<OrderJson>("/orders/order-1", JsonOptions);
        Assert.NotNull(order);
        Assert.Equal("Shipped", order.Status);
    }

    // A second ship after a real ship is a 409, not a second
    // notification: the order is no longer Created.
    [Fact]
    public async Task Ship_AfterShipped_Returns409()
    {
        using var factory = new SignalRApiFactory();
        using var client = ClientFor(factory, "alice", "Customer");

        var first = await client.PostAsync("/orders/order-1/ship", null);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        var second = await client.PostAsync("/orders/order-1/ship", null);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    // Only the owner (or an admin) may ship: bob shipping alice's
    // order is a 403, and the order stays Created.
    [Fact]
    public async Task Ship_ByNonOwner_Returns403_OrderStaysCreated()
    {
        using var factory = new SignalRApiFactory();
        using var client = ClientFor(factory, "bob", "Customer");

        var response = await client.PostAsync("/orders/order-1/ship", null);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        using var ownerClient = ClientFor(factory, "alice", "Customer");
        var order = await ownerClient.GetFromJsonAsync<OrderJson>("/orders/order-1", JsonOptions);
        Assert.NotNull(order);
        Assert.Equal("Created", order.Status);
    }

    // The right password logs in. This is the control for the 401
    // tests below: if the hasher broke login for everyone, these
    // would pass on their own, and this test would catch it.
    [Fact]
    public async Task Login_CorrectPassword_Returns200WithToken()
    {
        using var factory = new SignalRApiFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/auth/login",
            new { username = "alice", password = SignalRApiFactory.AlicePassword });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LoginJson>(JsonOptions);
        Assert.NotNull(body);
        Assert.False(string.IsNullOrWhiteSpace(body.AccessToken));
        Assert.Equal("Customer", body.Role);
    }

    // A wrong password returns 401, whatever its length: a short
    // one, and one much longer than the real password. The old
    // SHA-256 code needed the hash trick to avoid a 500 on a
    // different-length password; PasswordHasher handles any length.
    // An empty password is a 401 too, never a 500.
    [Theory]
    [InlineData("wrong-password")]
    [InlineData("a-very-long-wrong-password-that-is-much-longer-than-the-real-one-0123456789")]
    [InlineData("")]
    public async Task Login_WrongOrEmptyPassword_Returns401(string password)
    {
        using var factory = new SignalRApiFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/auth/login",
            new { username = "alice", password });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // One ship sends exactly one OrderStatusChanged message to the
    // client watching that order. The client connects over the
    // in-memory test server, joins order-1's group, and waits for
    // the message after the ship.
    // Six login tries in one minute from one client: the first five
    // reach the login handler (401 for a wrong password) and the
    // sixth is refused by the limiter with 429 and a Retry-After
    // header, so a good client knows when to try again. The factory
    // is fresh per test, so no other test spends this budget.
    [Fact]
    public async Task Login_SixthTryInOneMinute_Returns429WithRetryAfter()
    {
        using var factory = new SignalRApiFactory();
        using var client = factory.CreateClient();

        HttpResponseMessage? sixth = null;
        for (var i = 0; i < 6; i++)
        {
            var response = await client.PostAsJsonAsync("/auth/login",
                new { username = "alice", password = "wrong-password" });
            if (i < 5)
            {
                Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
                response.Dispose();
            }
            else
            {
                sixth = response;
            }
        }

        Assert.NotNull(sixth);
        Assert.Equal(HttpStatusCode.TooManyRequests, sixth.StatusCode);
        Assert.NotNull(sixth.Headers.RetryAfter);
        sixth.Dispose();
    }

    // This test was skipped until the hub-identity bug was fixed:
    // Context.UserIdentifier was always null, because SignalR's own
    // provider reads only the NameIdentifier claim and my tokens
    // carry only "sub" and "role". Program.cs now registers a
    // provider that reads "sub", so JoinOrderGroup sees the user.
    [Fact]
    public async Task Ship_SendsExactlyOneOrderStatusChanged_ToWatchingClient()
    {
        using var factory = new SignalRApiFactory();
        var token = MintToken("alice", "Customer");

        var received = new List<StatusUpdate>();
        var firstMessage = new TaskCompletionSource<StatusUpdate>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        await using var connection = new HubConnectionBuilder()
            .WithUrl(new Uri(factory.Server.BaseAddress, "hubs/orders"), options =>
            {
                // Long polling only: the test server has no real
                // socket, so a WebSocket try would fail against
                // localhost and fall back anyway. The transport does
                // not change what the test proves: one ship, one message.
                options.Transports = Microsoft.AspNetCore.Http.Connections.HttpTransportType.LongPolling;
                options.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
                options.AccessTokenProvider = () => Task.FromResult<string?>(token);
            })
            .Build();

        connection.On<StatusUpdate>("OrderStatusChanged", update =>
        {
            lock (received)
            {
                received.Add(update);
            }
            firstMessage.TrySetResult(update);
        });

        await connection.StartAsync();
        await connection.InvokeAsync("JoinOrderGroup", "order-1");

        using var client = ClientFor(factory, "alice", "Customer");
        var ship = await client.PostAsync("/orders/order-1/ship", null);
        Assert.Equal(HttpStatusCode.OK, ship.StatusCode);

        // The message must arrive within 10 seconds, or the ship
        // did not notify the group.
        var update = await firstMessage.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal("order-1", update.OrderId);
        Assert.Equal("Shipped", update.Status);

        // A short settle wait: a second copy of the message would
        // arrive here, and the test must catch it.
        await Task.Delay(300);
        lock (received)
        {
            Assert.Single(received);
        }

        await connection.StopAsync();
    }

    public sealed record OrderJson(string Id, string Status, string OwnerUserId);
    public sealed record LoginJson(string AccessToken, string Role);
    public sealed record StatusUpdate(string OrderId, string Status);
}
