# 03 — Caching with Redis

## TL;DR

I cache the product list for 60 seconds, and I clear the cache on every write. The database is always right. The cache is only a fast copy.

## The problem I hit

My store home page called the database on every visit. The product list took 200 milliseconds, and with 100 users at once the database was slow for everyone. Caching fixed the speed — and taught me the next lesson: note 08.

## How it works

```mermaid
flowchart LR
    A[Request] --> B{Cache hit?}
    B -->|Yes| C[Return cached page]
    B -->|No| D[One request rebuilds it]
    D --> E[Read one page from DB]
    E --> F[Store page, return it]
    G[Create / update / delete] --> H[Clear the cache]
```

```csharp
// CacheService.cs: I cache one page of DTOs, never the whole table.
public sealed class CacheService
{
    private readonly IDistributedCache _cache;
    private readonly ILogger<CacheService> _logger;

    // One short lock against a stampede: only one request rebuilds.
    private readonly SemaphoreSlim _rebuildLock = new(1, 1);

    public async Task<(List<Product> Items, bool FromCache)> GetPagedProductsAsync(
        int page, int pageSize, Func<Task<List<Product>>> loadFromSource)
    {
        var key = $"products:page:{page}:{pageSize}";

        try
        {
            var cached = await _cache.GetStringAsync(key);
            if (cached is not null)
            {
                return (JsonSerializer.Deserialize<List<Product>>(cached)!, true);
            }
        }
        catch (Exception ex)
        {
            // Redis is down: I log it and fall back.
            _logger.LogWarning(ex, "Cache read failed. Falling back to the source.");
            return (await loadFromSource(), false);
        }

        // Short lock: only one request rebuilds.
        // The rest wait briefly, then read the fresh cache.
        var lockTaken = await _rebuildLock.WaitAsync(TimeSpan.FromSeconds(2));
        try
        {
            var items = await loadFromSource();
            if (lockTaken)
            {
                await _cache.SetStringAsync(key, JsonSerializer.Serialize(items),
                    new DistributedCacheEntryOptions
                    {
                        AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60)
                    });
            }
            return (items, false);
        }
        finally
        {
            if (lockTaken) _rebuildLock.Release();
        }
    }
}
```

```csharp
// A DTO page + X-Cache, so I see HIT or MISS with curl.
app.MapGet("/products", async (HttpContext http, CacheService cache,
    int page = 1, int pageSize = 20) =>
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
```

I use `IDistributedCache` in my code. Locally I use in-memory cache, in production I use Redis, and the code stays the same — only the setup changes. The key names the data: `products:page:2:20`. I cache a page of DTOs, never tracked entities and never the whole table. The lock stops a stampede, and the write path clears the cache — both rules live in note 08.

> 💡 **Why this matters:** `IDistributedCache` is the trick: my code never says Redis or memory. I swap the setup, not the code.

### Switching to Redis

```bash
dotnet add package Microsoft.Extensions.Caching.StackExchangeRedis
```

```csharp
// Replace AddDistributedMemoryCache() in Program.cs with:
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration["Redis:Connection"];
    options.InstanceName = "Store_";
});
```

I set `Redis:Connection` in config. The endpoint code does not change.

## What can go wrong

- A shared key for private data leaks it: `orders:user-5` must include the user id.
- A cache with no expiry: the data stays forever. I always set one.
- A huge cached object: I cache a page of DTOs, not the whole table.

> ⚠️ **Watch out:** a key that forgets the page number serves page 1 to everyone. My key names the page, the size — and the user, when the data is private.

## When to use it

| Situation | My choice |
|---|---|
| One server, learning | In-memory cache through `IDistributedCache` |
| Many servers, production | Redis, same code, different setup |
| A slow query | I fix the query first — a cache hides a slow query, it never fixes it |
| User data | A key that includes the user id, never a shared key |

## Try it

1. First request is a miss (`X-Cache: MISS`), second is a hit (`X-Cache: HIT`).
2. I stop Redis and check that the API still answers from the database.

> 📌 **Remember:** the database is the source of truth. Always. I clear the fast copy when the truth changes.

## Exit checklist

- [ ] My key is clear, my expiry is set, and my write path clears the cache.
- [ ] I cache a page of DTOs, never the whole table or tracked entities.
- [ ] A cache failure falls back to the database.
- [ ] I read note 08 for the stampede lock and the invalidation rules.

---

← Previous: [Roles and Authorization](02-roles-authorization.md) | [Next: Caching: Invalidation and Stampedes →](08-caching-invalidation.md) | [↑ Level contents](../README.md)
