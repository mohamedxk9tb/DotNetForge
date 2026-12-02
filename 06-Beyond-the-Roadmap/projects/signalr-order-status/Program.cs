// SignalR order-status demo — Level 6 small project.
// Open http://localhost:5000 in two tabs, log in as two different users,
// and ship one order: only the tab watching that order updates.
// Uses the hub from OrdersHub.cs, with [Authorize] and an ownership check.
// Run: dotnet run

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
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
builder.Services.AddScoped<OrderNotifier>();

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
        // on the way in ("sub" stays "sub"). With the default true,
        // User.FindFirst("sub") returns null.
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

app.MapHub<OrdersHub>("/hubs/orders");

// Demo login: alice and bob, both role Customer; admin is role Admin.
// Passwords come from DemoAuth:* configuration (env vars DemoAuth__AlicePassword, ...).
// In Development only, a missing password falls back to a dev-only default.
app.MapPost("/auth/login", (LoginRequest request, TimeProvider time) =>
{
    var users = new Dictionary<string, (string Password, string Role)>
    {
        ["alice"] = (GetDemoPassword(app, "AlicePassword", "alice-dev-only"), "Customer"),
        ["bob"] = (GetDemoPassword(app, "BobPassword", "bob-dev-only"), "Customer"),
        ["admin"] = (GetDemoPassword(app, "AdminPassword", "admin-dev-only"), "Admin")
    };
    if (!users.TryGetValue(request.Username, out var user)
        || !CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(request.Password),
            Encoding.UTF8.GetBytes(user.Password)))
        return Results.Unauthorized();

    var claims = new[]
    {
        new Claim(ClaimTypes.NameIdentifier, request.Username),
        new Claim(ClaimTypes.Role, user.Role)
    };
    var token = new JwtSecurityToken(
        issuer: jwtIssuer, audience: jwtAudience, claims: claims,
        expires: time.GetUtcNow().AddMinutes(15).UtcDateTime,
        signingCredentials: new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)), SecurityAlgorithms.HmacSha256));
    return Results.Ok(new { accessToken = new JwtSecurityTokenHandler().WriteToken(token), role = user.Role });
});

// Get one order. Only its owner (or an admin) may read it.
app.MapGet("/orders/{id}", (string id, IOrderStore store, ClaimsPrincipal user) =>
{
    var order = store.Get(id);
    if (order is null)
        return Results.NotFound();
    if (order.OwnerUserId != user.FindFirstValue(ClaimTypes.NameIdentifier) && !user.IsInRole("Admin"))
        return Results.Forbid();
    return Results.Ok(new { order.Id, order.Status, order.OwnerUserId });
}).RequireAuthorization();

// Ship an order. Only its owner (or an admin) may ship it.
// Shipping notifies the order's SignalR group at once.
app.MapPost("/orders/{id}/ship", async (string id, IOrderStore store, OrderNotifier notifier, ClaimsPrincipal user) =>
{
    var order = store.Get(id);
    if (order is null)
        return Results.NotFound();
    if (order.OwnerUserId != user.FindFirstValue(ClaimTypes.NameIdentifier) && !user.IsInRole("Admin"))
        return Results.Forbid();
    if (order.Status != "Created")
        return Results.Conflict(new { error = $"Only a Created order can ship (status is {order.Status})." });

    store.SetStatus(id, "Shipped");
    await notifier.OrderShippedAsync(id, "Shipped");
    return Results.Ok(new { id, status = "Shipped" });
}).RequireAuthorization();

app.Run();

static string GetDemoPassword(WebApplication application, string key, string devDefault)
{
    var value = application.Configuration[$"DemoAuth:{key}"];
    if (!string.IsNullOrWhiteSpace(value))
        return value;
    if (application.Environment.IsDevelopment())
    {
        Console.WriteLine($"WARNING: DemoAuth:{key} is not set. I use a dev-only default password.");
        return devDefault;
    }
    return string.Empty;
}

// This class makes Program testable from a test project.
public partial class Program
{
}

public sealed record LoginRequest(string Username, string Password);

namespace SignalRDemo
{
    public sealed record OrderRecord(string Id, string Status, string OwnerUserId);

    public interface IOrderStore
    {
        OrderRecord? Get(string id);
        void SetStatus(string id, string status);
    }

    // Two demo orders: order-1 belongs to alice, order-2 belongs to bob.
    public sealed class InMemoryOrderStore : IOrderStore
    {
        private readonly Dictionary<string, OrderRecord> _orders = new()
        {
            ["order-1"] = new("order-1", "Created", "alice"),
            ["order-2"] = new("order-2", "Created", "bob")
        };

        public OrderRecord? Get(string id)
            => _orders.TryGetValue(id, out var order) ? order : null;

        public void SetStatus(string id, string status)
        {
            if (_orders.TryGetValue(id, out var order))
                _orders[id] = order with { Status = status };
        }
    }
}
