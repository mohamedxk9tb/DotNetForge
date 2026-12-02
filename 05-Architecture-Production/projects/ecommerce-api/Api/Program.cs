// Ecommerce API — capstone for Level 5.
// Minimal API with clean layers in one project:
//   Models:    Models/Product.cs, Models/Order.cs
//   Data:      Data/ShopDbContext.cs (EF Core, SQLite by default, SQL Server in compose)
//   Services:  Services/EcommerceService.cs (validation, rules, persistent store)
//   Api:       this file (HTTP only, no business rules)
// The API never returns entities: every endpoint returns a DTO.
// Run: dotnet run
// Then: curl http://localhost:5000/health

using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using EcommerceApi.Data;
using EcommerceApi.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// --- Database: SQLite by default (local file shop.db), SQL Server in docker-compose.
// One connection string name in the whole track: "ShopDb".
var provider = builder.Configuration["Database:Provider"] ?? "sqlite";
var connectionString = builder.Configuration.GetConnectionString("ShopDb")
    ?? (provider == "sqlserver"
        ? throw new InvalidOperationException("Connection string 'ShopDb' is missing.")
        : "Data Source=shop.db");
builder.Services.AddDbContext<ShopDbContext>(options =>
{
    if (provider.Equals("sqlserver", StringComparison.OrdinalIgnoreCase))
        options.UseSqlServer(connectionString);
    else
        options.UseSqlite(connectionString);
});

builder.Services.AddScoped<EcommerceService>();

// TimeProvider, not DateTime.UtcNow, for token expiry: tests can freeze
// the clock with a FakeTimeProvider instead of waiting for a token to expire.
builder.Services.AddSingleton(TimeProvider.System);

// --- JWT auth (Level 4 pattern): issuer and audience from configuration,
// the signing key from the environment or user secrets — never from a committed file.
// In Development only, a missing key means I generate a random one for this run
// and say so loudly: dev tokens will not survive a restart, and that is fine.
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "DotNetForge.EcommerceApi";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "DotNetForge.EcommerceApi";
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey))
{
    if (builder.Environment.IsDevelopment())
    {
        jwtKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        Console.WriteLine("WARNING: no Jwt:Key is set. I generated a random dev-only key for this run.");
        Console.WriteLine("Set it with user secrets or the Jwt__Key environment variable for stable tokens.");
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
    });
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Admin", policy => policy.RequireRole("Admin"));

var app = builder.Build();

// --- Persistence: in Development I create the local database file if it is
// missing and seed it once. This is EnsureCreated, not a migration:
// the real migration (dotnet ef migrations add ...) is the next step,
// and I do not claim one exists. In Production the database must already
// exist and be migrated by the deploy pipeline.
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
    await db.Database.EnsureCreatedAsync();
    if (!await db.Products.AnyAsync())
    {
        db.Products.AddRange(
            new EcommerceApi.Models.Product { Name = "Keyboard", Category = "Accessories", Price = 50, Stock = 20 },
            new EcommerceApi.Models.Product { Name = "Mouse", Category = "Accessories", Price = 25, Stock = 35 },
            new EcommerceApi.Models.Product { Name = "Monitor", Category = "Displays", Price = 200, Stock = 8 });
        await db.SaveChangesAsync();
    }
}

// One timing log line per request, even when it fails. Every line carries
// a requestId, so I can follow one request through the logs.
app.Use(async (context, next) =>
{
    var requestId = Guid.NewGuid().ToString("N")[..8];
    context.Items["RequestId"] = requestId;
    context.Response.Headers["X-Request-Id"] = requestId;
    var stopwatch = Stopwatch.StartNew();
    try
    {
        await next(context);
    }
    finally
    {
        stopwatch.Stop();
        var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
        logger.LogInformation(
            "Request {RequestId} {Method} {Path} finished in {ElapsedMs}ms with status {StatusCode}",
            requestId, context.Request.Method, context.Request.Path,
            stopwatch.ElapsedMilliseconds, context.Response.StatusCode);
    }
});

// Safe error page in production: never leak a stack trace to the client.
// UseExceptionHandler("/error") needs the /error endpoint below to exist.
// UseHttpsRedirection comes before UseHsts: HSTS alone leaves plain HTTP working.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
    app.UseHttpsRedirection();
    app.UseHsts();
}

app.UseAuthentication();
app.UseAuthorization();

app.Map("/error", () => Results.Problem("Something went wrong. Please try again."));

app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    environment = app.Environment.EnvironmentName,
    time = DateTimeOffset.UtcNow
}));

// --- Demo login (learning only). Two demo users, admin and customer.
// Passwords come from configuration (DemoAuth:AdminPassword / DemoAuth:CustomerPassword,
// env vars DemoAuth__AdminPassword / DemoAuth__CustomerPassword).
// In Development only, a missing password falls back to a dev-only default
// and I say so loudly. In Production a missing password means login is off.
app.MapPost("/auth/login", (LoginRequest request, TimeProvider time) =>
{
    var (adminPassword, customerPassword) = GetDemoPasswords(app);
    var role = request.Username switch
    {
        "admin" when PasswordMatches(request.Password, adminPassword) => "Admin",
        "customer" when PasswordMatches(request.Password, customerPassword) => "Customer",
        _ => null
    };
    if (role is null)
        return Results.Unauthorized();

    var claims = new[]
    {
        new Claim(ClaimTypes.NameIdentifier, request.Username),
        new Claim(ClaimTypes.Role, role)
    };
    var token = new JwtSecurityToken(
        issuer: jwtIssuer,
        audience: jwtAudience,
        claims: claims,
        expires: time.GetUtcNow().AddMinutes(15).UtcDateTime,
        signingCredentials: new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)), SecurityAlgorithms.HmacSha256));
    var tokenText = new JwtSecurityTokenHandler().WriteToken(token);
    return Results.Ok(new { accessToken = tokenText, expiresInMinutes = 15, role });
});

app.MapGet("/products", async (EcommerceService service, int page = 1, int pageSize = 20) =>
    Results.Ok(await service.GetProductsAsync(page, pageSize)));

app.MapGet("/products/{id:guid}", async (EcommerceService service, Guid id) =>
    await service.GetProductAsync(id) is { } product ? Results.Ok(product) : Results.NotFound());

app.MapPost("/products", async (EcommerceService service, CreateProductRequest request) =>
{
    try
    {
        var product = await service.CreateProductAsync(request);
        return Results.Created($"/products/{product.Id}", product);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
}).RequireAuthorization("Admin");

app.MapPut("/products/{id:guid}", async (EcommerceService service, Guid id, UpdateProductRequest request) =>
{
    try
    {
        var product = await service.UpdateProductAsync(id, request);
        return product is null ? Results.NotFound() : Results.Ok(product);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
}).RequireAuthorization("Admin");

app.MapDelete("/products/{id:guid}", async (EcommerceService service, Guid id) =>
    await service.DeleteProductAsync(id) ? Results.NoContent() : Results.NotFound())
    .RequireAuthorization("Admin");

app.MapPost("/orders", async (EcommerceService service, CreateOrderRequest request) =>
{
    try
    {
        var order = await service.CreateOrderAsync(request);
        return Results.Created($"/orders/{order.Id}", order);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
    catch (KeyNotFoundException ex)
    {
        return Results.NotFound(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
}).RequireAuthorization();

app.MapGet("/orders", async (EcommerceService service, int page = 1, int pageSize = 20) =>
    Results.Ok(await service.ListOrdersAsync(page, pageSize)));

app.MapGet("/orders/{id:guid}", async (EcommerceService service, Guid id) =>
    await service.GetOrderAsync(id) is { } order ? Results.Ok(order) : Results.NotFound());

app.MapPost("/orders/{id:guid}/cancel", async (EcommerceService service, Guid id) =>
{
    try
    {
        var order = await service.CancelOrderAsync(id);
        return order is null ? Results.NotFound() : Results.Ok(order);
    }
    catch (InvalidOperationException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
}).RequireAuthorization();

app.Run();

(string Admin, string Customer) GetDemoPasswords(WebApplication application)
{
    string GetPassword(string key, string devDefault)
    {
        var value = application.Configuration[$"DemoAuth:{key}"];
        if (!string.IsNullOrWhiteSpace(value))
            return value;
        if (application.Environment.IsDevelopment())
        {
            Console.WriteLine($"WARNING: DemoAuth:{key} is not set. I use a dev-only default password. Change it with the DemoAuth__{key} environment variable.");
            return devDefault;
        }
        return string.Empty; // Production without a configured password: login stays off.
    }

    return (GetPassword("AdminPassword", "admin-dev-only"), GetPassword("CustomerPassword", "customer-dev-only"));
}

static bool PasswordMatches(string given, string expected)
{
    if (string.IsNullOrEmpty(expected))
        return false;
    return CryptographicOperations.FixedTimeEquals(
        Encoding.UTF8.GetBytes(given), Encoding.UTF8.GetBytes(expected));
}

// This class makes Program testable from a test project.
public partial class Program
{
}

public sealed record LoginRequest(string Username, string Password);
