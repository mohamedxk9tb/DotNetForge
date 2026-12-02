# 03 — Caching with Redis

## TL;DR

I cache the product list for 60 seconds, and I clear the cache on every write. The database is always right. The cache is only a fast copy.

## The problem I hit

My store home page called the database on every visit. The product list query took 200 milliseconds, and with 100 users at the same time the database was slow for everyone. Then I added a cache and forgot to clear it: a price changed, and users bought at the old price for hours. Caching is simple to add and easy to get wrong.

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

    // One short lock against a stampede: when the cache is
    // empty, only one request rebuilds it.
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
            // Redis is down: I log it and fall back to the database.
            // A cache failure must never take my API down.
            _logger.LogWarning(ex, "Cache read failed. Falling back to the source.");
            return (await loadFromSource(), false);
        }

        // Short lock against a stampede: only one request rebuilds
        // the page. The rest wait briefly, then read the fresh cache.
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
// The endpoint: a DTO page + the X-Cache header, so I can see
// HIT or MISS with curl.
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

I use `IDistributedCache` in my code. Locally I use in-memory cache, in production I use Redis, and the code stays the same — only the setup changes. The key name matters: `products:page:2:20` tells me exactly what the data is. I cache a page of DTOs with `Select` and pagination, never full tracked entities and never the whole table.

💡 **Why this matters:** a cache stampede is a classic failure. The cache expires, 100 requests miss at once, and all hit the database. The short lock stops that: one request rebuilds, the rest wait and read the fresh cache.

### Cache invalidation on write

I clear the cache on every product create, update, and delete. That is called cache invalidation on write — not "write-through invalidation". Write-through means writing to the cache and the store together, which is a different pattern. My rule: the write path clears, and the 60-second expiry is only a safety net, so even a missed clear goes stale for at most one minute.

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

- Stale data: a price changes, the cache is not cleared, and users buy at the old price. I always clear on write, and I test it.
- A shared key for private data: `orders:user-5` must include the user id. A shared key for private data leaks data.
- A cache with no expiry: the data stays forever. I always set one.
- A huge cached object: I cache a page of DTOs, not the whole table.

⚠️ **Watch out:** to inspect my keys I run `SCAN 0 MATCH products:* COUNT 100` in `redis-cli` — never `KEYS products:*`. `KEYS` blocks the whole Redis server while it scans every key, and on a busy production server that is an outage I caused myself.

## When to use it

| Situation | My choice |
|---|---|
| One server, learning | In-memory cache through `IDistributedCache` |
| Many servers, production | Redis, same code, different setup |
| A slow query | I fix the query first — a cache hides a slow query, it never fixes it |
| User data | A key that includes the user id, never a shared key |

## Try it

1. First request is a miss (`X-Cache: MISS`), second is a hit (`X-Cache: HIT`).
2. I update a product price. The next request is a miss again, with the new price.
3. I stop Redis (or the cache) and check that the API still answers from the database.

📌 **Remember:** the database is the source of truth. Always. I clear the fast copy when the truth changes.

## Exit checklist

- [ ] My key is clear, my expiry is set, and my write path clears the cache.
- [ ] I cache a page of DTOs, never the whole table or tracked entities.
- [ ] A cache failure falls back to the database, and I have a stampede lock.
- [ ] I inspect keys with `SCAN`, never with `KEYS`.

---

← Previous: [Roles and Authorization](02-roles-authorization.md) | [Next: Background Jobs →](04-background-jobs.md) | [↑ Level contents](../README.md)
