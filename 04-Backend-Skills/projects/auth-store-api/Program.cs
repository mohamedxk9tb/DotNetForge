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
using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Image upload limits: the file itself may be at most 2 MiB — the
// file.Length check in the upload endpoint is the authoritative file
// limit. The request limit is 2 MiB + 64 KiB: a multipart request
// carries the file plus headers and boundaries, so a request limit
// set exactly equal to the file limit rejects a legal exactly-2 MiB
// file. The two numbers must never be set equal again.
const long MaxImageFileBytes = 2 * 1024 * 1024;
const long MaxImageRequestBytes = MaxImageFileBytes + 64 * 1024;

// Quota for the whole uploads folder (note 10): 100 MB.
const long MaxUploadsFolderBytes = 100 * 1024 * 1024;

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
//   with AddStackExchangeRedisCache. The cache API code stays the
//   same; the version counter must live in the shared store (Redis)
//   before invalidation works across instances — see CacheService.cs.
// Cross-instance staleness is capped only by the 60s TTL.
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<CacheService>();
builder.Services.AddSingleton<AuthService>();

// Background jobs: order emails run in the worker, not in the request.
// The queue is bounded (100 jobs). See JobQueue.cs and EmailWorker.cs.
// Jobs that fail 3 times land in DeadLetterQueue (see DeadLetterQueue.cs).
builder.Services.AddSingleton<JobQueue>();
builder.Services.AddSingleton<DeadLetterQueue>();

// Demo data. In a real app, use a database.
// I use ConcurrentDictionary, not List: many requests read and write
// these at the same time, and a shared List is not thread-safe.
// The email lives on the order itself, so the email job needs only
// the order id — EmailWorker reads the email from this store.
// I create the store before builder.Build() and register it, so the
// worker can take it through its constructor.
var orders = new ConcurrentDictionary<int, Order>(new[]
{
    new KeyValuePair<int, Order>(1, new(1, "2", 25.50m, "sara@example.com")),
    new KeyValuePair<int, Order>(2, new(2, "1", 999.99m, "admin@example.com")),
});
builder.Services.AddSingleton(orders);
builder.Services.AddHostedService<EmailWorker>();

// ProductId -> saved image file name (GUID name, never the user name).
// The mapping lives in a JSON sidecar file under uploads/ (see
// ProductImageMap below) and I load it at startup, so a file on disk
// still has an owner after a restart. The products themselves are
// demo data in memory; the mapping outlives them on purpose, so a
// download still works after a restart. Registered as a singleton so
// UploadCleanupWorker can drop mappings for files it deletes.
var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "uploads");
var productImages = new ConcurrentDictionary<int, string>();
ProductImageMap.Load(uploadsFolder, productImages);
builder.Services.AddSingleton(productImages);

// Cleanup for old uploads (note 10): once an hour, files older than
// 30 days go, and their mappings go with them.
builder.Services.AddHostedService(sp => new UploadCleanupWorker(
    uploadsFolder,
    sp.GetRequiredService<ConcurrentDictionary<int, string>>(),
    sp.GetRequiredService<ILogger<UploadCleanupWorker>>()));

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

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // MapInboundClaims = false: the handler must not rename JWT claims
        // on the way in. My tokens already carry the short standard names
        // ("sub", "name", "role"), so they arrive exactly as written.
        // NameClaimType = "sub" tells the framework that "sub" is the user
        // id, and RoleClaimType = "role" tells it where the role lives:
        // ClaimsIdentity.Name, IsInRole, and RequireRole all resolve from
        // these short names.
        options.MapInboundClaims = false;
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
            NameClaimType = "sub",
            RoleClaimType = "role",
            // ClockSkew = Zero: the 5-minute default lets an expired token
            // pass for 5 more minutes — a third of a 15-minute life.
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

// The orders store is created and registered above, before
// builder.Build(), so EmailWorker can read it through DI.
// The product image mapping is created and registered above too,
// so UploadCleanupWorker can read it through DI.

// Public login. Returns a JWT on success, 401 on failure.
// I check the typed password against the stored hash. I never compare
// a password with ==, and I never store a plain-text password.
app.MapPost("/login", (LoginRequest request, AuthService auth) =>
{
    var user = users.FirstOrDefault(u => u.UserName == request.UserName);
    if (user is null) return Results.Json(new { Error = "Invalid login." }, statusCode: 401);

    var check = hasher.VerifyHashedPassword(user, user.Password, request.Password);
    if (check == PasswordVerificationResult.Failed) return Results.Json(new { Error = "Invalid login." }, statusCode: 401);

    var token = auth.CreateToken(user.Id, user.UserName, user.Role);
    return Results.Ok(new { Token = token, Role = user.Role });
}).RequireRateLimiting("login");

// Who am I? Any logged-in user.
app.MapGet("/me", (ClaimsPrincipal user) =>
{
    // The token carries the short names "name" and "role", so I read
    // those — not the long ClaimTypes.* names this token never carries.
    var name = user.FindFirstValue("name");
    var role = user.FindFirstValue("role");
    return Results.Ok(new { Name = name, Role = role });
}).RequireAuthorization();

// Cached product list, one page at a time. The X-Cache header shows
// HIT or MISS, so I can see the cache working with curl.
// First request is a miss, second is a hit.
app.MapGet("/products", async (HttpContext http, CacheService cache, int page = 1, int pageSize = 20) =>
{
    page = Math.Max(page, 1);
    pageSize = Math.Clamp(pageSize, 1, 50);

    // I compute the offset in long: (page - 1) * pageSize passes
    // int.MaxValue for a huge page, and a wrapped-around negative
    // offset would silently return page 1's rows again. Past the
    // last row, the factory returns an empty page with the requested
    // page number, not page 1's rows.
    var offset = (long)(page - 1) * pageSize;

    var (items, fromCache) = await cache.GetPagedProductsAsync(page, pageSize, () =>
        Task.FromResult(offset >= products.Count
            ? new List<Product>()
            : products.Values
                .OrderBy(p => p.Id)
                .Skip((int)offset)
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
        return Results.Conflict(new { Error = $"A product with id {product.Id} already exists." });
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
        return Results.BadRequest(new { Error = "The id in the URL and the id in the body must match." });
    }
    if (!products.ContainsKey(id)) return Results.NotFound(new { Error = "Product not found." });

    var product = updated with { Id = id };
    products[id] = product;
    await cache.ClearProductsAsync();
    return Results.Ok(product);
}).RequireAuthorization("AdminOnly");

// Admin only: delete a product, then clear the cache. The image
// file goes with it, and the mapping is saved, so no orphan file
// is left on disk.
app.MapDelete("/products/{id:int}", async (int id, CacheService cache) =>
{
    if (!products.TryRemove(id, out _)) return Results.NotFound(new { Error = "Product not found." });
    if (productImages.TryRemove(id, out var fileName))
    {
        ProductImageMap.DeleteQuietly(Path.Combine(uploadsFolder, fileName));
        ProductImageMap.Save(uploadsFolder, productImages);
    }
    await cache.ClearProductsAsync();
    return Results.NoContent();
}).RequireAuthorization("AdminOnly");

// Admin only: upload a product image. Only JPG/PNG, max 2 MB.
// .DisableAntiforgery() is required here, not optional: .NET adds
// antiforgery metadata to a form endpoint by default, and without
// this call the endpoint throws a 500 for every upload, because no
// antiforgery middleware is registered. I disable it on purpose:
// this API authenticates with a Bearer token, not a cookie, so a
// cross-site form post cannot carry my callers' credentials and the
// CSRF token buys nothing. A cookie-auth app must not do this.
// The request-size limit below rejects an oversized upload before
// my code runs. The Length check after it runs only after Kestrel
// has already buffered the file, so it is a second check, not the
// first line of defence.
app.MapPost("/products/{id:int}/image", async (int id, IFormFile file) =>
{
    if (!products.ContainsKey(id)) return Results.NotFound(new { Error = "Product does not exist." });

    if (file is null || file.Length == 0)
        return Results.BadRequest(new { Error = "No file was uploaded." });

    // The file limit is 2 MiB, and this Length check is the
    // authoritative file limit. The request limit below is larger
    // (2 MiB + 64 KiB multipart overhead), so a legal exactly-2 MiB
    // file is never rejected by the request limit first.
    if (file.Length > MaxImageFileBytes)
        return Results.BadRequest(new { Error = "File is too large. Max size is 2 MB." });

    var allowed = new[] { ".jpg", ".jpeg", ".png" };
    var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
    if (!allowed.Contains(extension))
        return Results.BadRequest(new { Error = "Only .jpg and .png files are allowed." });

    // I check the real bytes, not only the name — and the bytes must
    // match the extension: PNG bytes with a .jpg name fail, and JPEG
    // bytes with a .png name fail. This is a prefix/signature check,
    // not a full decode: it proves the file starts like a real image,
    // not that every byte inside is valid. I read up to 8 bytes in a
    // loop, because one ReadAsync call may return fewer bytes.
    await using var stream = file.OpenReadStream();
    var header = new byte[8];
    var read = 0;
    while (read < header.Length)
    {
        var n = await stream.ReadAsync(header.AsMemory(read));
        if (n == 0) break;
        read += n;
    }
    if (!IsImageHeader(header, read, extension))
        return Results.BadRequest(new { Error = "File content does not match a valid image of the stated type." });

    // Quota (note 10): 100 MB for the whole uploads folder. I refuse
    // the upload when the folder is already full, before I save.
    Directory.CreateDirectory(uploadsFolder);
    var folderSize = new DirectoryInfo(uploadsFolder).EnumerateFiles().Sum(f => f.Length);
    if (folderSize + file.Length > MaxUploadsFolderBytes)
        return Results.BadRequest(new { Error = "Upload quota reached." });

    var safeName = $"{Guid.NewGuid()}{extension}";
    var path = Path.Combine(uploadsFolder, safeName);

    stream.Position = 0;
    await using var target = File.Create(path);
    await stream.CopyToAsync(target);

    // The new file is saved: only now do I swap the mapping and delete
    // the old file. A failed save keeps the old image, never a broken
    // one. The mapping is saved to the sidecar at once, so a restart
    // never loses it.
    var hadOld = productImages.TryGetValue(id, out var oldName);
    productImages[id] = safeName;
    if (!ProductImageMap.Save(uploadsFolder, productImages))
    {
        app.Logger.LogWarning("Could not save the product image mapping for product {ProductId}.", id);
    }
    if (hadOld && oldName is not null)
    {
        ProductImageMap.DeleteQuietly(Path.Combine(uploadsFolder, oldName));
    }
    return Results.Ok(new { ProductId = id, FileName = safeName });
})
.RequireAuthorization("AdminOnly")
.DisableAntiforgery()
.WithMetadata(new RequestSizeLimitAttribute(MaxImageRequestBytes));

// Anyone logged in: download a product image, served with the right
// content type. I never serve the uploads folder directly.
app.MapGet("/products/{id:int}/image", (int id) =>
{
    if (!productImages.TryGetValue(id, out var fileName)) return Results.NotFound(new { Error = "Product image not found." });
    var path = Path.Combine(Directory.GetCurrentDirectory(), "uploads", fileName);
    if (!File.Exists(path)) return Results.NotFound(new { Error = "Product image not found." });
    var contentType = Path.GetExtension(fileName).ToLowerInvariant() switch
    {
        ".png" => "image/png",
        _ => "image/jpeg",
    };
    return Results.File(path, contentType);
}).RequireAuthorization();

static bool IsImageHeader(byte[] header, int read, string extension)
{
    // PNG: the full 8-byte signature, 89 50 4E 47 0D 0A 1A 0A.
    // A 4-byte prefix is not enough: a file can start with the PNG
    // magic and still not be a PNG. JPEG starts with FF D8 FF.
    // The bytes must match the extension: PNG bytes with a .jpg name
    // fail, and JPEG bytes with a .png name fail.
    var isPng = read >= 8 && header[0] == 0x89 && header[1] == 0x50
        && header[2] == 0x4E && header[3] == 0x47 && header[4] == 0x0D
        && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A;
    var isJpeg = read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
    return extension switch
    {
        ".png" => isPng,
        ".jpg" or ".jpeg" => isJpeg,
        _ => false,
    };
}

// Owner or Admin. No one else can read an order.
app.MapGet("/orders/{id:int}", (int id, ClaimsPrincipal user) =>
{
    if (!orders.TryGetValue(id, out var order)) return Results.NotFound(new { Error = "Order not found." });

    var userId = user.FindFirstValue("sub");
    var isAdmin = user.IsInRole(Roles.Admin);
    if (!isAdmin && order.UserId != userId) return Results.Forbid();

    return Results.Ok(order);
}).RequireAuthorization();

// Anyone logged in: create an order, fast. I save the order, enqueue
// the confirmation email, and return 201 at once. The slow email runs
// in EmailWorker, with retries. The request never waits for the email,
// unless the queue is full: a full queue makes the writer wait
// (backpressure by design).
// The email address comes from the request: it is where I send the
// confirmation for this order. The id is optional: I use the given id
// when it is there (so I can send order 999 and watch its first email
// try fail on purpose, or order 998 and watch it land in the
// dead-letter queue after 3 tries), or the next free id when it is not.
// Two creates at the same instant can pick the same id; the loser gets
// a 409 and retries. A real app uses a database id.
app.MapPost("/orders", async (CreateOrderRequest request, JobQueue queue, ClaimsPrincipal user) =>
{
    if (request.Total <= 0)
        return Results.BadRequest(new { Error = "Total must be more than zero." });
    if (string.IsNullOrWhiteSpace(request.Email))
        return Results.BadRequest(new { Error = "Email is required." });

    var userId = user.FindFirstValue("sub");
    if (userId is null)
        return Results.Json(new { Error = "User id not found in token." }, statusCode: 401);

    var id = request.Id ?? (orders.IsEmpty ? 1 : orders.Keys.Max() + 1);
    var order = new Order(id, userId, request.Total, request.Email);
    if (!orders.TryAdd(order.Id, order))
        return Results.Conflict(new { Error = $"An order with id {order.Id} already exists." });

    // The job carries only the order id. The worker reads the email
    // from the saved order above.
    await queue.EnqueueAsync(new EmailJob(order.Id));
    return Results.Created($"/orders/{order.Id}", order);
}).RequireAuthorization();

// Admin only: peek at the dead-letter queue. Reading never clears
// it: each entry is a job that failed 3 times, and each one is a bug
// I still have to fix (note 09). I inspect first, then acknowledge
// each entry once I fixed its cause. I check it every day.
app.MapGet("/admin/dead-letters", (DeadLetterQueue deadLetters) =>
{
    return Results.Ok(deadLetters.PeekAll());
}).RequireAuthorization("AdminOnly");

// Admin only: acknowledge one dead letter, by order id. Only this
// removes the entry — a second GET after this shows it gone.
app.MapPost("/admin/dead-letters/{id:int}/acknowledge", (int id, DeadLetterQueue deadLetters) =>
{
    if (!deadLetters.TryAcknowledge(id))
        return Results.NotFound(new { Error = $"No dead letter for order {id}." });
    return Results.Ok(new { Acknowledged = id });
}).RequireAuthorization("AdminOnly");

app.Run();

// Types used by the endpoints and by CacheService.cs.
// Product is defined once, here. CacheService.cs uses this type.
public sealed record Product(int Id, string Name, decimal Price);

public sealed record Order(int Id, string UserId, decimal Total, string Email);

public sealed record LoginRequest(string UserName, string Password);

// Body of POST /orders. Id is optional: I use it when it is given,
// or the next free id when it is not. Email is where the confirmation goes.
public sealed record CreateOrderRequest(int? Id, decimal Total, string Email);

// DemoUser.Password holds the PasswordHasher hash, never a plain password.
public sealed record DemoUser(string Id, string UserName, string Password, string Role);

// Role names in one place. I never write "Admin" as a string
// in ten places: one typo would open an admin endpoint.
public static class Roles
{
    public const string Admin = "Admin";
    public const string User = "User";
}

// The product image mapping on disk: uploads/product-images.json,
// one product id -> GUID file name. I save it after every upload,
// replace, and delete, and load it at startup, so a restart never
// loses the link between a product and its file. The write goes to a
// temp file first, then moves over the old file, so a crash mid-write
// never leaves half a JSON file behind. A corrupt sidecar loads as
// empty: the files stay on disk, and the next upload re-links them.
public static class ProductImageMap
{
    public const string SidecarFileName = "product-images.json";

    public static void Load(string folder, ConcurrentDictionary<int, string> map)
    {
        try
        {
            var path = Path.Combine(folder, SidecarFileName);
            if (!File.Exists(path)) return;
            var saved = JsonSerializer.Deserialize<Dictionary<int, string>>(File.ReadAllText(path));
            if (saved is null) return;
            foreach (var pair in saved)
            {
                map[pair.Key] = pair.Value;
            }
        }
        catch
        {
            // A corrupt sidecar must never stop startup.
        }
    }

    // Returns false when the save failed; the caller logs it.
    public static bool Save(string folder, ConcurrentDictionary<int, string> map)
    {
        try
        {
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, SidecarFileName);
            var temp = Path.Combine(folder, SidecarFileName + ".tmp");
            File.WriteAllText(temp, JsonSerializer.Serialize(map));
            File.Move(temp, path, overwrite: true);
            return true;
        }
        catch
        {
            return false;
        }
    }

    // Best effort: a missing file, or one already gone, is not an error.
    public static void DeleteQuietly(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch
        {
        }
    }
}

// Upload cleanup (note 10): once an hour, I delete image files older
// than 30 days and drop their mappings, then save the sidecar. The
// sidecar itself and temp files are never deleted. A file that still
// has a mapping is only deleted when it is old — the mapping goes
// with it, so the download returns 404 instead of serving a deleted
// file. One failed file never stops the rest.
public sealed class UploadCleanupWorker : BackgroundService
{
    private readonly string _folder;
    private readonly ConcurrentDictionary<int, string> _productImages;
    private readonly ILogger<UploadCleanupWorker> _logger;

    public UploadCleanupWorker(
        string folder,
        ConcurrentDictionary<int, string> productImages,
        ILogger<UploadCleanupWorker> logger)
    {
        _folder = folder;
        _productImages = productImages;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                CleanupOnce();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Upload cleanup failed.");
            }
            await Task.Delay(TimeSpan.FromHours(1), token);
        }
    }

    private void CleanupOnce()
    {
        var folder = new DirectoryInfo(_folder);
        if (!folder.Exists) return;
        var cutoff = DateTime.UtcNow.AddDays(-30);
        var removedAny = false;
        foreach (var file in folder.EnumerateFiles())
        {
            if (file.Name == ProductImageMap.SidecarFileName
                || file.Name.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            if (file.CreationTimeUtc >= cutoff) continue;
            try
            {
                file.Delete();
                foreach (var pair in _productImages)
                {
                    if (pair.Value == file.Name)
                    {
                        _productImages.TryRemove(pair.Key, out _);
                        removedAny = true;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not delete old upload {FileName}.", file.Name);
            }
        }
        if (removedAny)
        {
            ProductImageMap.Save(_folder, _productImages);
        }
    }
}

public partial class Program { }
