// Program.cs - auth-store-api
// .NET 10, C# 14, nullable enabled. Minimal API.
// Login returns a JWT. Products are cached. Admin only can change products.
// WARNING: demo code for learning only. The JWT secret and the demo users
// come from User Secrets, never from code or committed config. Demo
// passwords are hashed in memory at startup with PasswordHasher. Real apps
// must use a database, refresh tokens, and a revoke plan.

using System.Collections.Concurrent;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Fail fast: the JWT secret must come from User Secrets or env vars.
// I never ship a default secret, and I never commit one.
// The app throws InvalidOperationException at startup (not a null
// error later) when the secret is missing or shorter than 32 chars.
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
    LoadDemoUser("Admin", "1", Roles.Admin),
    LoadDemoUser("Sara", "2", Roles.User),
};

// Cache: in-memory locally. Swap to Redis in production (see README):
//   dotnet add package Microsoft.Extensions.Caching.StackExchangeRedis
//   then set "Redis:Connection" in config and replace the line below
//   with AddStackExchangeRedisCache. No other code changes.
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSingleton<CacheService>();
builder.Services.AddSingleton<AuthService>();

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
        await context.HttpContext.Response.WriteAsync(
            "Too many requests. Try again later.", token);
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

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "DotNetForge",
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "DotNetForge-Api",
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole(Roles.Admin));
});

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

// Demo data. In a real app, use a database.
// I use ConcurrentDictionary, not List: many requests read and write
// these at the same time, and a shared List is not thread-safe.
var products = new ConcurrentDictionary<int, Product>(new[]
{
    new KeyValuePair<int, Product>(1, new(1, "Laptop", 999.99m)),
    new KeyValuePair<int, Product>(2, new(2, "Mouse", 25.50m)),
    new KeyValuePair<int, Product>(3, new(3, "Keyboard", 49.99m)),
});

var orders = new ConcurrentDictionary<int, Order>(new[]
{
    new KeyValuePair<int, Order>(1, new(1, "2", 25.50m)),
    new KeyValuePair<int, Order>(2, new(2, "1", 999.99m)),
});

// ProductId -> saved image file name (GUID name, never the user name).
var productImages = new ConcurrentDictionary<int, string>();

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
}).RequireRateLimiting("login");

// Who am I? Any logged-in user.
app.MapGet("/me", (ClaimsPrincipal user) =>
{
    var name = user.FindFirstValue(ClaimTypes.Name);
    var role = user.FindFirstValue(ClaimTypes.Role);
    return Results.Ok(new { Name = name, Role = role });
}).RequireAuthorization();

// Cached product list, one page at a time. The X-Cache header shows
// HIT or MISS, so I can see the cache working with curl.
// First request is a miss, second is a hit.
app.MapGet("/products", async (HttpContext http, CacheService cache, int page = 1, int pageSize = 20) =>
{
    page = Math.Max(page, 1);
    pageSize = Math.Clamp(pageSize, 1, 50);

    var (items, fromCache) = await cache.GetPagedProductsAsync(page, pageSize, () =>
        Task.FromResult(products.Values
            .OrderBy(p => p.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList()));

    http.Response.Headers["X-Cache"] = fromCache ? "HIT" : "MISS";
    return Results.Ok(new { items, totalCount = products.Count, page, pageSize });
});

// Admin only: create a product, then clear the cache.
app.MapPost("/products", async (Product product, CacheService cache) =>
{
    if (!products.TryAdd(product.Id, product))
    {
        return Results.Conflict($"A product with id {product.Id} already exists.");
    }
    await cache.ClearProductsAsync();
    return Results.Created($"/products/{product.Id}", product);
}).RequireAuthorization("AdminOnly");

// Admin only: update a product, then clear the cache.
// The id in the URL wins. If the body carries a different id, I
// reject the request instead of silently saving the wrong product.
app.MapPut("/products/{id:int}", async (int id, Product updated, CacheService cache) =>
{
    if (updated.Id != 0 && updated.Id != id)
    {
        return Results.BadRequest("The id in the URL and the id in the body must match.");
    }
    if (!products.ContainsKey(id)) return Results.NotFound();

    var product = updated with { Id = id };
    products[id] = product;
    await cache.ClearProductsAsync();
    return Results.Ok(product);
}).RequireAuthorization("AdminOnly");

// Admin only: delete a product, then clear the cache.
app.MapDelete("/products/{id:int}", async (int id, CacheService cache) =>
{
    if (!products.TryRemove(id, out _)) return Results.NotFound();
    productImages.TryRemove(id, out _);
    await cache.ClearProductsAsync();
    return Results.NoContent();
}).RequireAuthorization("AdminOnly");

// Admin only: upload a product image. Only JPG/PNG, max 2 MB.
// No DisableAntiforgery() here: this project has no antiforgery
// middleware, so that call would change nothing. If I add
// AddAntiforgery later, curl must send the token instead.
// The request-size limit below rejects an oversized upload before
// my code runs. The Length check after it runs only after Kestrel
// has already buffered the file, so it is a second check, not the
// first line of defence.
app.MapPost("/products/{id:int}/image", async (int id, IFormFile file) =>
{
    if (!products.ContainsKey(id)) return Results.NotFound("Product does not exist.");

    if (file is null || file.Length == 0)
        return Results.BadRequest("No file was uploaded.");

    if (file.Length > 2 * 1024 * 1024)
        return Results.BadRequest("File is too large. Max size is 2 MB.");

    var allowed = new[] { ".jpg", ".jpeg", ".png" };
    var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
    if (!allowed.Contains(extension))
        return Results.BadRequest("Only .jpg and .png files are allowed.");

    await using var stream = file.OpenReadStream();
    var header = new byte[8];
    var read = await stream.ReadAsync(header);
    if (read < 4 || !IsImageHeader(header))
        return Results.BadRequest("File content is not a valid image.");

    var safeName = $"{Guid.NewGuid()}{extension}";
    var folder = Path.Combine(Directory.GetCurrentDirectory(), "uploads");
    Directory.CreateDirectory(folder);
    var path = Path.Combine(folder, safeName);

    stream.Position = 0;
    await using var target = File.Create(path);
    await stream.CopyToAsync(target);

    productImages[id] = safeName;
    return Results.Ok(new { ProductId = id, FileName = safeName });
})
.RequireAuthorization("AdminOnly")
.WithMetadata(new RequestSizeLimitAttribute(2 * 1024 * 1024));

// Anyone logged in: download a product image, served with the right
// content type. I never serve the uploads folder directly.
app.MapGet("/products/{id:int}/image", (int id) =>
{
    if (!productImages.TryGetValue(id, out var fileName)) return Results.NotFound();
    var path = Path.Combine(Directory.GetCurrentDirectory(), "uploads", fileName);
    if (!File.Exists(path)) return Results.NotFound();
    var contentType = Path.GetExtension(fileName).ToLowerInvariant() switch
    {
        ".png" => "image/png",
        _ => "image/jpeg",
    };
    return Results.File(path, contentType);
}).RequireAuthorization();

static bool IsImageHeader(byte[] header)
{
    // JPEG starts with FF D8 FF. PNG starts with 89 50 4E 47.
    var isJpeg = header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
    var isPng = header[0] == 0x89 && header[1] == 0x50
        && header[2] == 0x4E && header[3] == 0x47;
    return isJpeg || isPng;
}

// Owner or Admin. No one else can read an order.
app.MapGet("/orders/{id:int}", (int id, ClaimsPrincipal user) =>
{
    if (!orders.TryGetValue(id, out var order)) return Results.NotFound();

    var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
    var isAdmin = user.IsInRole(Roles.Admin);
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

// Role names in one place. I never write "Admin" as a string
// in ten places: one typo would open an admin endpoint.
public static class Roles
{
    public const string Admin = "Admin";
    public const string User = "User";
}
