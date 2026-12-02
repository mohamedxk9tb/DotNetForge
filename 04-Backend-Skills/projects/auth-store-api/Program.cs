// Program.cs - auth-store-api
// .NET 10, C# 14, nullable enabled. Minimal API.
// Login returns a JWT. Products are cached. Admin only can change products.
// WARNING: demo code for learning only. The JWT secret and the demo users
// come from User Secrets, never from code or committed config. Demo
// passwords are hashed in memory at startup with PasswordHasher. Real apps
// must use a database, refresh tokens, and a revoke plan.

using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Fail fast: the JWT secret must come from User Secrets or env vars.
// I never ship a default secret, and I never commit one.
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
{
    throw new InvalidOperationException(
        "Jwt:Key is missing or too short. Set a long random secret (at least 32 characters) with: " +
        "dotnet user-secrets set \"Jwt:Key\" \"<long random secret>\"");
}

// Demo users come from User Secrets only. I hash each password in memory
// at startup and keep only the hash. Nothing plain-text lives here.
var hasher = new PasswordHasher<DemoUser>();

DemoUser LoadDemoUser(string key, string id, string role)
{
    var section = builder.Configuration.GetSection($"DemoUsers:{key}");
    var userName = section["UserName"];
    var password = section["Password"];
    if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
    {
        throw new InvalidOperationException(
            $"Demo user '{key}' is not configured. Set it with User Secrets: " +
            $"dotnet user-secrets set \"DemoUsers:{key}:UserName\" \"...\" and " +
            $"dotnet user-secrets set \"DemoUsers:{key}:Password\" \"...\"");
    }

    var user = new DemoUser(id, userName, string.Empty, role);
    return user with { Password = hasher.HashPassword(user, password) };
}

var users = new List<DemoUser>
{
    LoadDemoUser("Admin", "1", "Admin"),
    LoadDemoUser("Sara", "2", "User"),
};

// Cache: in-memory locally. Swap to Redis in production (see README).
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSingleton<CacheService>();
builder.Services.AddSingleton<AuthService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Issuer"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
});

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

// Demo data. In a real app, use a database.
var products = new List<Product>
{
    new(1, "Laptop", 999.99m),
    new(2, "Mouse", 25.50m),
    new(3, "Keyboard", 49.99m),
};

var orders = new List<Order>
{
    new(1, "2", 25.50m),
    new(2, "1", 999.99m),
};

// Public login. Returns a JWT on success, 401 on failure.
// I check the typed password against the stored hash. I never compare
// a password with ==, and I never store a plain-text password.
app.MapPost("/login", (LoginRequest request, AuthService auth) =>
{
    var user = users.FirstOrDefault(u => u.UserName == request.UserName);
    if (user is null) return Results.Unauthorized();

    var check = hasher.VerifyHashedPassword(user, user.Password, request.Password);
    if (check == PasswordVerificationResult.Failed) return Results.Unauthorized();

    var token = auth.CreateToken(user.Id, user.UserName, user.Role);
    return Results.Ok(new { Token = token, Role = user.Role });
});

// Who am I? Any logged-in user.
app.MapGet("/me", (ClaimsPrincipal user) =>
{
    var name = user.FindFirstValue(ClaimTypes.Name);
    var role = user.FindFirstValue(ClaimTypes.Role);
    return Results.Ok(new { Name = name, Role = role });
}).RequireAuthorization();

// Cached product list. First request is a miss, second is a hit.
app.MapGet("/products", async (CacheService cache) =>
{
    var cached = await cache.GetProductsAsync();
    if (cached is not null) return Results.Ok(cached);

    await cache.SetProductsAsync(products);
    return Results.Ok(products);
});

// Admin only: create a product, then clear the cache.
app.MapPost("/products", async (Product product, CacheService cache) =>
{
    products.Add(product);
    await cache.ClearProductsAsync();
    return Results.Created($"/products/{product.Id}", product);
}).RequireAuthorization("AdminOnly");

// Admin only: update a product, then clear the cache.
app.MapPut("/products/{id:int}", async (int id, Product updated, CacheService cache) =>
{
    var index = products.FindIndex(p => p.Id == id);
    if (index < 0) return Results.NotFound();
    products[index] = updated;
    await cache.ClearProductsAsync();
    return Results.Ok(updated);
}).RequireAuthorization("AdminOnly");

// Admin only: delete a product, then clear the cache.
app.MapDelete("/products/{id:int}", async (int id, CacheService cache) =>
{
    var product = products.FirstOrDefault(p => p.Id == id);
    if (product is null) return Results.NotFound();
    products.Remove(product);
    await cache.ClearProductsAsync();
    return Results.NoContent();
}).RequireAuthorization("AdminOnly");

// Owner or Admin. No one else can read an order.
app.MapGet("/orders/{id:int}", (int id, ClaimsPrincipal user) =>
{
    var order = orders.FirstOrDefault(o => o.Id == id);
    if (order is null) return Results.NotFound();

    var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
    var isAdmin = user.IsInRole("Admin");
    if (!isAdmin && order.UserId != userId) return Results.Forbid();

    return Results.Ok(order);
}).RequireAuthorization();

app.Run();

// Types used by the endpoints and by CacheService.cs.
// Product is defined once, here. CacheService.cs uses this type.
public sealed record Product(int Id, string Name, decimal Price);

public sealed record Order(int Id, string UserId, decimal Total);

public sealed record LoginRequest(string UserName, string Password);

// DemoUser.Password holds the PasswordHasher hash, never a plain password.
public sealed record DemoUser(string Id, string UserName, string Password, string Role);
