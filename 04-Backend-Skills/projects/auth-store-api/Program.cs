// Program.cs - auth-store-api
// .NET 8, C# 12, nullable enabled. Minimal API.
// Login returns a JWT. Products are cached. Admin only can change products.
// WARNING: demo code for learning only. Demo users and plain-text password
// checks are NOT for production. Real apps must hash passwords and use a
// database. The JWT secret must come from User Secrets or env vars.

using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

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
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)),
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

// Demo users. Passwords are plain text ONLY for this learning demo.
// Real apps must store a strong hash, never a plain password.
var users = new List<DemoUser>
{
    new("1", "admin", "admin123", "Admin"),
    new("2", "sara", "sara123", "User"),
};

// Public login. Returns a JWT on success, 401 on failure.
app.MapPost("/login", (LoginRequest request, AuthService auth) =>
{
    var user = users.FirstOrDefault(u =>
        u.UserName == request.UserName && u.Password == request.Password);
    if (user is null) return Results.Unauthorized();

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

public sealed record DemoUser(string Id, string UserName, string Password, string Role);
