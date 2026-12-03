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
using System.Threading.RateLimiting;
using EcommerceApi.Data;
using EcommerceApi.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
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
        // on the way in. My tokens already carry the short standard names
        // ("sub", "role"), so they arrive exactly as written.
        // NameClaimType = "sub" tells the framework that "sub" is the user
        // id, and RoleClaimType = "role" tells it where the role lives:
        // IsInRole and RequireRole resolve from these short names.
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
    });
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Admin", policy => policy.RequireRole("Admin"));

// --- Demo login passwords: I hash each configured demo password once
// here, at startup, with PasswordHasher, and keep only the hash in
// memory. The plain password never lives past this point, and login
// verifies against the hash. I never compare a password with ==, and
// I never store a plain-text password. A missing password means that
// demo user cannot log in, and I say so loudly.
var passwordHasher = new PasswordHasher<DemoUser>();

DemoUser? LoadDemoUser(string username, string configKey, string role)
{
    var password = builder.Configuration[$"DemoAuth:{configKey}"];
    if (string.IsNullOrWhiteSpace(password))
    {
        Console.WriteLine($"WARNING: DemoAuth:{configKey} is not set. Demo login for '{username}' is off. Set it with the DemoAuth__{configKey} environment variable, user secrets, or the local appsettings.Development.json (never committed).");
        return null;
    }

    var user = new DemoUser(username, string.Empty, role);
    return user with { Password = passwordHasher.HashPassword(user, password) };
}

var adminUser = LoadDemoUser("admin", "AdminPassword", "Admin");
var customerUser = LoadDemoUser("customer", "CustomerPassword", "Customer");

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

var app = builder.Build();

// --- Persistence: in Development I apply my migrations at startup,
// then seed the demo products once. MigrateAsync runs the migrations
// in Migrations/ (created with `dotnet ef migrations add`) and records
// each one in the __EFMigrationsHistory table, so the next model
// change gets its own migration instead of a rebuild. EnsureCreated
// is gone: it builds a schema with no history, so a later model
// change would have nowhere to go. In Production I do NOT migrate
// at startup: the deploy pipeline runs `dotnet ef database update`
// against the production database first, so the schema is already
// there when the app starts.
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
    await db.Database.MigrateAsync();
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
    // If next() throws, the client gets a 500 from the error handler,
    // but Response.StatusCode is still the default 200 here — so I
    // log 500 myself instead of recording a 200 for a failed request.
    var failed = false;
    try
    {
        await next(context);
    }
    catch
    {
        failed = true;
        throw;
    }
    finally
    {
        stopwatch.Stop();
        var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
        logger.LogInformation(
            "Request {RequestId} {Method} {Path} finished in {ElapsedMs}ms with status {StatusCode}",
            requestId, context.Request.Method, context.Request.Path,
            stopwatch.ElapsedMilliseconds, failed ? 500 : context.Response.StatusCode);
    }
});

// Safe error page in production: never leak a stack trace to the client.
// UseExceptionHandler("/error") needs the /error endpoint below to exist.
// HSTS and HTTPS redirection are both on outside Development; either
// order works — what matters is that both are on.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.Map("/error", () => Results.Problem("Something went wrong. Please try again."));

// A real probe, not a static answer: I ask the database if it can
// connect, and I only say "healthy" when it says yes. A load balancer
// or Docker HEALTHCHECK trusts this answer, so a "healthy" that never
// checks the database would keep a broken app in rotation.
// 200 = healthy, 503 = unhealthy (database unreachable).
app.MapGet("/health", async (ShopDbContext db) =>
{
    var databaseOk = false;
    try
    {
        databaseOk = await db.Database.CanConnectAsync();
    }
    catch
    {
        databaseOk = false;
    }

    var body = new
    {
        status = databaseOk ? "healthy" : "unhealthy",
        database = databaseOk ? "ok" : "unavailable",
        environment = app.Environment.EnvironmentName,
        time = DateTimeOffset.UtcNow
    };
    return databaseOk ? Results.Ok(body) : Results.Json(body, statusCode: 503);
});

// --- Demo login (learning only). Two demo users, admin and customer.
// Passwords come from configuration only (DemoAuth:AdminPassword /
// DemoAuth:CustomerPassword): user secrets, env vars
// (DemoAuth__AdminPassword / DemoAuth__CustomerPassword), or the local
// appsettings.Development.json, which holds dev-only defaults and is
// never committed. No password lives in this code: each password was
// hashed once at startup (see LoadDemoUser above) and login verifies
// against the hash. A missing password means that demo user cannot
// log in. In Production that is the only behavior; in Development
// the local file supplies the defaults.
app.MapPost("/auth/login", (LoginRequest request, TimeProvider time) =>
{
    // VerifyHashedPassword throws on a null password, and an empty
    // password is never a match anyway: both are a plain 401.
    if (string.IsNullOrEmpty(request.Password))
        return Results.Json(new { Error = "Invalid login." }, statusCode: 401);

    var user = request.Username switch
    {
        "admin" when adminUser is not null
            && passwordHasher.VerifyHashedPassword(adminUser, adminUser.Password, request.Password) != PasswordVerificationResult.Failed => adminUser,
        "customer" when customerUser is not null
            && passwordHasher.VerifyHashedPassword(customerUser, customerUser.Password, request.Password) != PasswordVerificationResult.Failed => customerUser,
        _ => null
    };
    if (user is null)
        return Results.Json(new { Error = "Invalid login." }, statusCode: 401);

    // The token carries the short names "sub" (the user name here) and
    // "role". Validation sets NameClaimType = "sub" and
    // RoleClaimType = "role", so RequireRole below reads the "role" claim.
    var claims = new[]
    {
        new Claim(JwtRegisteredClaimNames.Sub, user.UserName),
        new Claim("role", user.Role)
    };
    var token = new JwtSecurityToken(
        issuer: jwtIssuer,
        audience: jwtAudience,
        claims: claims,
        expires: time.GetUtcNow().AddMinutes(15).UtcDateTime,
        signingCredentials: new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)), SecurityAlgorithms.HmacSha256));
    var tokenText = new JwtSecurityTokenHandler().WriteToken(token);
    return Results.Ok(new { accessToken = tokenText, expiresInMinutes = 15, role = user.Role });
}).RequireRateLimiting("login");

app.MapGet("/products", async (EcommerceService service, int page = 1, int pageSize = 20) =>
    Results.Ok(await service.GetProductsAsync(page, pageSize)));

app.MapGet("/products/{id:guid}", async (EcommerceService service, Guid id) =>
    await service.GetProductAsync(id) is { } product ? Results.Ok(product) : Results.NotFound(new { Error = "Product was not found." }));

app.MapPost("/products", async (EcommerceService service, CreateProductRequest request) =>
{
    try
    {
        var product = await service.CreateProductAsync(request);
        return Results.Created($"/products/{product.Id}", product);
    }
    catch (ArgumentException)
    {
        return Results.BadRequest(new { Error = "The product data was not valid." });
    }
}).RequireAuthorization("Admin");

app.MapPut("/products/{id:guid}", async (EcommerceService service, Guid id, UpdateProductRequest request) =>
{
    try
    {
        var product = await service.UpdateProductAsync(id, request);
        return product is null ? Results.NotFound(new { Error = "Product was not found." }) : Results.Ok(product);
    }
    catch (ArgumentException)
    {
        return Results.BadRequest(new { Error = "The product data was not valid." });
    }
}).RequireAuthorization("Admin");

app.MapDelete("/products/{id:guid}", async (EcommerceService service, Guid id) =>
    await service.DeleteProductAsync(id) ? Results.NoContent() : Results.NotFound(new { Error = "Product was not found." }))
    .RequireAuthorization("Admin");

app.MapPost("/orders", async (EcommerceService service, CreateOrderRequest request, ClaimsPrincipal user) =>
{
    // The owner's id is the short "sub" claim from the token.
    // Nominal ownership: the demo login has one shared "customer"
    // account, so every customer order carries sub "customer" today.
    // The shape is still right — one caller, one owner per order —
    // and a real user store gives each caller their own sub without
    // changing this code.
    var userId = user.FindFirstValue("sub");
    if (string.IsNullOrEmpty(userId))
        return Results.Json(new { Error = "User id not found in token." }, statusCode: 401);

    try
    {
        var order = await service.CreateOrderAsync(request, userId);
        return Results.Created($"/orders/{order.Id}", order);
    }
    catch (ArgumentException)
    {
        return Results.BadRequest(new { Error = "The order data was not valid." });
    }
    catch (KeyNotFoundException)
    {
        return Results.NotFound(new { Error = "Product was not found." });
    }
    catch (InvalidOperationException)
    {
        return Results.BadRequest(new { Error = "Not enough stock." });
    }
}).RequireAuthorization();

app.MapGet("/orders", async (EcommerceService service, ClaimsPrincipal user, int page = 1, int pageSize = 20) =>
    Results.Ok(await service.ListOrdersAsync(page, pageSize, user.FindFirstValue("sub"), user.IsInRole("Admin"))))
    .RequireAuthorization();

app.MapGet("/orders/{id:guid}", async (EcommerceService service, ClaimsPrincipal user, Guid id) =>
    await service.GetOrderAsync(id, user.FindFirstValue("sub"), user.IsInRole("Admin")) is { } order ? Results.Ok(order) : Results.NotFound(new { Error = "Order was not found." }))
    .RequireAuthorization();

app.MapPost("/orders/{id:guid}/cancel", async (EcommerceService service, ClaimsPrincipal user, Guid id) =>
{
    try
    {
        var order = await service.CancelOrderAsync(id, user.FindFirstValue("sub"), user.IsInRole("Admin"));
        return order is null ? Results.NotFound(new { Error = "Order was not found." }) : Results.Ok(order);
    }
    catch (InvalidOperationException)
    {
        return Results.Conflict(new { Error = "Only a Created order can be cancelled." });
    }
}).RequireAuthorization();

app.Run();

// This class makes Program testable from a test project.
public partial class Program
{
}

public sealed record LoginRequest(string Username, string Password);

// DemoUser.Password holds the PasswordHasher hash, never a plain password.
public sealed record DemoUser(string UserName, string Password, string Role);
