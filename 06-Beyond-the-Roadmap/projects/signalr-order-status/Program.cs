// SignalR order-status demo — Level 6 small project.
// Open http://localhost:5000 in two tabs, log in as two different users,
// and ship one order: only the tab watching that order updates.
// Uses the hub from OrdersHub.cs, with [Authorize] and an ownership check.
// Run: dotnet run

using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.SignalR;
using Microsoft.IdentityModel.Tokens;
using SignalRDemo;

var builder = WebApplication.CreateBuilder(args);

// Demo order store: two orders, each owned by one demo user.
// In a real app this is a database table, not a dictionary.
builder.Services.AddSingleton<IOrderStore, InMemoryOrderStore>();
// TimeProvider, not DateTime.UtcNow, for token expiry: tests can freeze
// the clock with a FakeTimeProvider instead of waiting for a token to expire.
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSignalR();
// SignalR's own user-id provider reads only the NameIdentifier claim,
// which my tokens never carry: they carry "sub" and "role", and
// MapInboundClaims = false means "sub" is never renamed to
// NameIdentifier. So I register a provider that reads "sub" —
// without it Context.UserIdentifier is always null and JoinOrderGroup
// throws "Unknown user." for every user.
builder.Services.AddSingleton<IUserIdProvider, SubUserIdProvider>();
builder.Services.AddScoped<OrderNotifier>();

// Rate limiting: login is the first target for bots, so it gets a
// strict limit. Over the limit the API returns 429 with a Retry-After
// header, so a good client knows when to try again.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, token) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter =
                ((int)retryAfter.TotalSeconds).ToString();
        }
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        context.HttpContext.Response.ContentType = "application/json";
        await context.HttpContext.Response.WriteAsync(
            "{\"Error\":\"Too many requests. Try again later.\"}", token);
    };

    options.AddPolicy("login", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

// JWT auth (same pattern as the Level 5 capstone). Issuer and audience
// from configuration; the signing key from the environment or user secrets.
// In Development only, a missing key means I generate a random one for
// this run and say so loudly.
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "DotNetForge.SignalRDemo";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "DotNetForge.SignalRDemo";
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey))
{
    if (builder.Environment.IsDevelopment())
    {
        jwtKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        Console.WriteLine("WARNING: no Jwt:Key is set. I generated a random dev-only key for this run.");
    }
    else
    {
        throw new InvalidOperationException("Missing Jwt:Key. Set it as an environment variable or a secret.");
    }
}

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // MapInboundClaims = false: the handler must not rename JWT claims
        // on the way in. My tokens already carry the short standard names
        // ("sub", "role"), so they arrive exactly as written.
        // NameClaimType = "sub" tells the framework that "sub" is the user
        // id for Identity.Name, and RoleClaimType = "role" tells it where
        // the role lives, so IsInRole resolves from the short name.
        // SignalR does not read NameClaimType: it reads
        // Context.UserIdentifier from IUserIdProvider, so the
        // SubUserIdProvider registered above reads "sub" for it.
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            NameClaimType = "sub",
            RoleClaimType = "role",
            // ClockSkew = Zero: the 5-minute default lets an expired token
            // pass for 5 more minutes — a third of a 15-minute life.
            ClockSkew = TimeSpan.Zero
        };
        // SignalR in the browser sends the token in the query string,
        // because WebSockets cannot set an Authorization header.
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var token = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(token) && path.StartsWithSegments("/hubs/orders"))
                    context.Token = token;
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapHub<OrdersHub>("/hubs/orders");

// Demo passwords are hashed once at startup with PasswordHasher and only
// the hash stays in memory. I never compare a password with ==, and I
// never keep a plain-text password after startup. The passwords come
// from DemoAuth:* configuration only — the dev-only defaults live in
// appsettings.Development.json (gitignored, local), or in environment
// variables (DemoAuth__AlicePassword, ...), or in user secrets.
// There is no password fallback in code: if a password is not
// configured, that user cannot log in, and the app says so.
var passwordHasher = new PasswordHasher<DemoUser>();
var demoUsers = new Dictionary<string, DemoUser>
{
    ["alice"] = LoadDemoUser(passwordHasher, app.Configuration, "AlicePassword", "alice", "Customer"),
    ["bob"] = LoadDemoUser(passwordHasher, app.Configuration, "BobPassword", "bob", "Customer"),
    ["admin"] = LoadDemoUser(passwordHasher, app.Configuration, "AdminPassword", "admin", "Admin")
};

// Demo login: alice and bob, both role Customer; admin is role Admin.
// I check the typed password against the stored hash. A wrong password
// of any length, and an empty password, both return 401, never a 500.
// The login endpoint is rate limited: 5 tries per minute per IP.
app.MapPost("/auth/login", (LoginRequest request, TimeProvider time) =>
{
    if (string.IsNullOrEmpty(request.Username)
        || !demoUsers.TryGetValue(request.Username, out var user)
        || string.IsNullOrWhiteSpace(user.PasswordHash)
        || string.IsNullOrEmpty(request.Password)
        || passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
        return Results.Json(new { Error = "Invalid login." }, statusCode: 401);

    // The token carries the short names "sub" (the user name here) and
    // "role". The hub's SubUserIdProvider reads "sub", so
    // Context.UserIdentifier in the hub resolves to this same value.
    var claims = new[]
    {
        new Claim(JwtRegisteredClaimNames.Sub, request.Username),
        new Claim("role", user.Role)
    };
    var token = new JwtSecurityToken(
        issuer: jwtIssuer, audience: jwtAudience, claims: claims,
        expires: time.GetUtcNow().AddMinutes(15).UtcDateTime,
        signingCredentials: new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)), SecurityAlgorithms.HmacSha256));
    return Results.Ok(new { accessToken = new JwtSecurityTokenHandler().WriteToken(token), role = user.Role });
}).RequireRateLimiting("login");

// Get one order. Only its owner (or an admin) may read it.
app.MapGet("/orders/{id}", (string id, IOrderStore store, ClaimsPrincipal user) =>
{
    var order = store.Get(id);
    if (order is null)
        return Results.NotFound();
    if (order.OwnerUserId != user.FindFirstValue("sub") && !user.IsInRole("Admin"))
        return Results.Forbid();
    return Results.Ok(new { order.Id, order.Status, order.OwnerUserId });
}).RequireAuthorization();

// Ship an order. Only its owner (or an admin) may ship it.
// Shipping notifies the order's SignalR group at once.
// The change is one atomic step: TrySetStatus flips Created to Shipped
// only when the order is still Created, so two ships at the same
// instant cannot both win — the loser gets a 409 — and the
// notification goes out exactly once, for the one real ship.
app.MapPost("/orders/{id}/ship", async (string id, IOrderStore store, OrderNotifier notifier, ClaimsPrincipal user) =>
{
    var order = store.Get(id);
    if (order is null)
        return Results.NotFound();
    if (order.OwnerUserId != user.FindFirstValue("sub") && !user.IsInRole("Admin"))
        return Results.Forbid();
    if (!store.TrySetStatus(id, "Created", "Shipped"))
        return Results.Conflict(new { error = $"Only a Created order can ship (status is {store.Get(id)?.Status})." });

    await notifier.OrderShippedAsync(id, "Shipped");
    return Results.Ok(new { id, status = "Shipped" });
}).RequireAuthorization();

app.Run();

static DemoUser LoadDemoUser(PasswordHasher<DemoUser> hasher, IConfiguration configuration, string key, string userName, string role)
{
    var password = configuration[$"DemoAuth:{key}"];
    if (string.IsNullOrWhiteSpace(password))
    {
        // No fallback in code: an unconfigured demo user cannot log in.
        // The empty hash never verifies, because the login handler
        // rejects an empty hash before checking the password.
        Console.WriteLine($"WARNING: DemoAuth:{key} is not set. That demo user cannot log in until it is set (see README.md).");
        return new DemoUser(userName, string.Empty, role);
    }
    var user = new DemoUser(userName, string.Empty, role);
    return user with { PasswordHash = hasher.HashPassword(user, password) };
}

// This class makes Program testable from a test project.
public partial class Program
{
}

public sealed record LoginRequest(string Username, string Password);

namespace SignalRDemo
{
    public sealed record OrderRecord(string Id, string Status, string OwnerUserId);

    // DemoUser.PasswordHash holds the PasswordHasher hash, never a plain password.
    public sealed record DemoUser(string UserName, string PasswordHash, string Role);

    public interface IOrderStore
    {
        OrderRecord? Get(string id);

        // One atomic step: change the status only when it is still the
        // expected one. Two ships at the same instant cannot both win:
        // the loser gets false and answers 409. I keep no separate
        // non-atomic setter next to it, so no one can reintroduce the
        // check-then-act race by calling the wrong method.
        bool TrySetStatus(string id, string expectedStatus, string newStatus);
    }

    // SignalR reads Context.UserIdentifier from IUserIdProvider, not
    // from NameClaimType: its own provider reads only the
    // NameIdentifier claim, which my tokens never carry. I read "sub"
    // instead. A missing "sub" returns null, so an unknown caller
    // stays unknown instead of crashing the hub.
    public sealed class SubUserIdProvider : IUserIdProvider
    {
        public string? GetUserId(HubConnectionContext connection)
            => connection.User?.FindFirstValue("sub");
    }

    // Two demo orders: order-1 belongs to alice, order-2 belongs to bob.
    // ConcurrentDictionary, not Dictionary: many requests read and write
    // this store at the same time, and a plain Dictionary is not safe
    // to share between threads.
    public sealed class InMemoryOrderStore : IOrderStore
    {
        private readonly ConcurrentDictionary<string, OrderRecord> _orders = new()
        {
            ["order-1"] = new("order-1", "Created", "alice"),
            ["order-2"] = new("order-2", "Created", "bob")
        };

        public OrderRecord? Get(string id)
            => _orders.TryGetValue(id, out var order) ? order : null;

        public bool TrySetStatus(string id, string expectedStatus, string newStatus)
        {
            if (!_orders.TryGetValue(id, out var current))
                return false;
            if (current.Status != expectedStatus)
                return false;
            // TryUpdate compares the whole record, so the change lands
            // only when nothing else changed the order since I read it.
            // A record compares by value, so the compare is exact.
            return _orders.TryUpdate(id, current with { Status = newStatus }, current);
        }
    }
}
