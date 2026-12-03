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

![Caching flow](../../assets/caching-flow.svg)

Read the diagram: a request first checks the cache — a hit returns the page at once. A miss means one request rebuilds it from the database and stores it for 60 seconds, and every write clears it.

![Caching flow, animated](../../assets/animated/caching-flow.svg)

```csharp
// CacheService.cs: the simple version first — one key for the whole list.
public sealed class CacheService
{
    private readonly IDistributedCache _cache;
    private const string ProductsKey = "products:all";

    public async Task<List<Product>?> GetProductsAsync()
    {
        var json = await _cache.GetStringAsync(ProductsKey);
        return json is null ? null : JsonSerializer.Deserialize<List<Product>>(json);
    }

    public async Task SetProductsAsync(List<Product> products)
    {
        await _cache.SetStringAsync(ProductsKey, JsonSerializer.Serialize(products),
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60)
            });
    }

    public Task ClearProductsAsync() => _cache.RemoveAsync(ProductsKey);
}
```

The simple version is the one task 3 builds: one key, `products:all`, 60 seconds. It breaks when the list grows — so I page it next. The project keeps both: the simple methods above and the paged read below.

```csharp
// CacheService.cs, grown: one page at a time, with a rebuild lock.
// I cache one page of plain product records, never the whole table.
public sealed class CacheService
{
    private readonly IDistributedCache _cache;
    private readonly ILogger<CacheService> _logger;

    // One short lock against a stampede: only one request rebuilds.
    // (`SemaphoreSlim` is a small lock: only one request holds it at a time.)
    private readonly SemaphoreSlim _rebuildLock = new(1, 1);

    // Cache version, kept in the shared store (note 08) and read on
    // every call: a field would belong to one instance only, so a
    // write on another server would never clear my pages.
    private const string VersionKey = "products:version";

    public async Task<(List<Product> Items, bool FromCache)> GetPagedProductsAsync(
        int page, int pageSize, Func<Task<List<Product>>> loadFromSource)
    {
        var version = await GetVersionAsync();
        var key = $"products:v{version}:page:{page}:{pageSize}";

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

        // Short lock: only one request rebuilds. Double-checked locking:
        // I read the cache again after the wait, whether I took the lock
        // or not — another request may have filled it while I waited.
        // On a timeout I wait briefly and read once more, instead of
        // loading from the source at once.
        var lockTaken = await _rebuildLock.WaitAsync(TimeSpan.FromSeconds(2));
        try
        {
            var again = await TryReadCacheAsync(key);
            if (again is not null)
            {
                return (again, true);
            }

            if (!lockTaken)
            {
                // The rebuild is still running: I give it a moment,
                // then read the cache once more before I load myself.
                await Task.Delay(TimeSpan.FromMilliseconds(500));
                again = await TryReadCacheAsync(key);
                if (again is not null)
                {
                    return (again, true);
                }
            }

            var items = await loadFromSource();
            if (lockTaken)
            {
                // A failed cache write must never become a 500:
                // I log it and return the loaded items.
                try
                {
                    await _cache.SetStringAsync(key, JsonSerializer.Serialize(items),
                        new DistributedCacheEntryOptions
                        {
                            AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60)
                        });
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Cache write failed. The API still works without it.");
                }
            }
            return (items, false);
        }
        finally
        {
            if (lockTaken) _rebuildLock.Release();
        }
    }

    // One cache read that never throws: a failed re-read is a miss,
    // and the caller rebuilds from the source.
    private async Task<List<Product>?> TryReadCacheAsync(string key)
    {
        try
        {
            var json = await _cache.GetStringAsync(key);
            return json is null ? null : JsonSerializer.Deserialize<List<Product>>(json);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Cache re-read failed. Rebuilding from the source.");
            return null;
        }
    }

    // The version lives in the shared store, read on every paged call.
    // A missing or unreadable version means 0, never a 500.
    private async Task<int> GetVersionAsync()
    {
        try
        {
            var raw = await _cache.GetStringAsync(VersionKey);
            return raw is not null && int.TryParse(raw, out var version) ? version : 0;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Cache version read failed. Using version 0.");
            return 0;
        }
    }
}
```

```csharp
// A page + X-Cache, so I see HIT or MISS with curl.
app.MapGet("/products", async (HttpContext http, CacheService cache,
    int page = 1, int pageSize = 20) =>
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
```

I use `IDistributedCache` in my code. Locally I use in-memory cache, in production I use Redis, and the cache API code stays the same — only the setup changes. But the version counter must live in the shared store (Redis) before invalidation works across instances: a counter in a field belongs to one server, so a write on another server would never clear my pages. Cross-instance staleness is capped only by the 60s TTL. The simple key is `products:all` — one key for the whole list. The paged keys carry the version: `products:v1:page:2:20` — the version comes from note 08, so a write kills every old page at once. I cache a page of plain product records, never tracked entities and never the whole table. The lock stops a stampede: after the wait I read the cache again before I rebuild, and a waiter whose wait timed out reads once more instead of loading at once. A failed cache write never becomes a 500 — the `Set` is wrapped in `try/catch` and I return the loaded items. The write path clears the cache — the rules live in note 08. The project's `ClearProductsAsync` does both: it bumps the version in the shared store and removes `products:all`.

> 💡 **Why this matters:** `IDistributedCache` is the trick: my code never says Redis or memory. I swap the setup, not the code.

### Switching to Redis

```bash
# I run Redis with Docker before I switch the setup:
docker run -d -p 6379:6379 redis:7-alpine
```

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

I set `Redis:Connection` in config. The endpoint code does not change — the cache API code stays the same, and the version counter already lives in the shared store, so invalidation works across instances.

## What can go wrong

- A shared key for private data leaks it: `orders:user-5` must include the user id.
- A cache with no expiry: the data stays forever. I always set one.
- A huge cached object: I cache a page of plain records, not the whole table.
- A cache write that fails inside the lock: without a `try/catch` around the `Set`, the failure becomes a 500 for the one request that rebuilt. I wrap the `Set`, log the failure, and return the loaded items.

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
2. After I switch to Redis, I stop Redis and check that the API still answers from the database.

> 📌 **Remember:** the database is the source of truth. Always. I clear the fast copy when the truth changes.

## Exit checklist

- [ ] My key is clear, my expiry is set, and my write path clears the cache.
- [ ] I cache a page of plain records, never the whole table or tracked entities.
- [ ] A cache failure falls back to the database.
- [ ] I read note 08 for the stampede lock and the invalidation rules.

---

← Previous: [Roles and Authorization](02-roles-authorization.md) | [Next: Caching: Invalidation and Stampedes →](08-caching-invalidation.md) | [↑ Level contents](../README.md)

Task: [task3.md](../tasks/task3.md) | Example: [03-caching-redis.cs](../examples/03-caching-redis.cs)
