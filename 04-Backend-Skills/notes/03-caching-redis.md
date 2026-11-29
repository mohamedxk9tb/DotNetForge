# 03 — Caching with Redis

## The real problem

A store home page called the database on every visit. The product list query took 200 milliseconds. With 100 users at the same time, the database was slow for everyone. The site felt broken at noon, every day.

Worse, one day the product list changed, but users still saw the old price for hours. The team had added a cache, but they never cleared it.
Caching is simple to add and easy to get wrong. You must know what to cache, for how long, and when to clear it.

## Options

**Option A: In-memory cache.** ASP.NET Core has `IMemoryCache`. It is fast and needs no extra server. It is good for one server and for learning. The problem: each server has its own cache. With many servers, users see different data.

**Option B: Distributed cache with Redis.** Redis is a fast server that stores key-value data in memory. All app servers share the same cache. `IDistributedCache` is the .NET interface for it. Redis is the standard choice in production. The cost: you must run and monitor one more server.

**Option C: No cache, faster query.** Add a database index, or load less data. This is often the right first step. A cache hides a slow query. It does not fix it. Fix the query first, then add a cache if you still need it.

## Trade-offs

In-memory cache is free and simple, but it does not scale across servers. Redis scales and is shared, but it adds a network call and a new failure point. If Redis is down, your app must still work, or it must fail in a clear way.

A cache also adds stale data risk. Every cached item needs a clear expiry and a clear invalidation rule.

## The senior decision and why

Use `IDistributedCache` in code. Use in-memory cache locally for learning, and Redis in production. The code stays the same. Only the setup changes. That is the power of an interface.

Cache the product list for 60 seconds. Clear the cache on every product create, update, or delete. This is called write-through invalidation. The read is fast, and the write keeps the data fresh.

Why 60 seconds? It is a good balance: fast for most reads, stale for at most one minute. We also clear the cache on write.

## Code

```csharp
using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;

public sealed class CacheService
{
    private readonly IDistributedCache _cache;

    public CacheService(IDistributedCache cache)
    {
        _cache = cache;
    }

    public async Task<List<Product>?> GetProductsAsync()
    {
        var json = await _cache.GetStringAsync("products:all");
        if (json is null) return null;
        return JsonSerializer.Deserialize<List<Product>>(json);
    }

    public async Task SetProductsAsync(List<Product> products)
    {
        var json = JsonSerializer.Serialize(products);
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60)
        };
        await _cache.SetStringAsync("products:all", json, options);
    }

    public async Task ClearProductsAsync()
    {
        await _cache.RemoveAsync("products:all");
    }
}
```

Setup in `Program.cs`:

```csharp
// Local learning: in-memory cache. No Redis needed.
builder.Services.AddDistributedMemoryCache();

// Production: Redis. Uncomment this and remove the line above.
// builder.Services.AddStackExchangeRedisCache(options =>
// {
//     options.Configuration = builder.Configuration["Redis:Connection"];
//     options.InstanceName = "Store_";
// });

builder.Services.AddSingleton<CacheService>();
```

Use it in an endpoint:

```csharp
app.MapGet("/products", async (CacheService cache, AppDbContext db) =>
{
    var cached = await cache.GetProductsAsync();
    if (cached is not null) return Results.Ok(cached);

    var products = await db.Products.ToListAsync();
    await cache.SetProductsAsync(products);
    return Results.Ok(products);
});
```

## Line-by-line walkthrough

`IDistributedCache` is an interface. Your code does not know if the cache is memory or Redis. That makes testing easy and switching easy.

`GetStringAsync("products:all")` reads by key. The key name matters. Use a clear pattern: `products:all`, `product:42`, `user:7:orders`. A good key name tells you what the data is.

If the result is `null`, it is a cache miss. Go to the database, then store the result. If not, return it at once.

`AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60)` sets a hard expiry. After 60 seconds, the item is gone, even if it is used often. This limits stale data.

`ClearProductsAsync` calls `RemoveAsync`. Call it after every write. If you forget this call, the cache will serve old data until it expires. That is the most common caching bug.

`AddDistributedMemoryCache` is for local work. `AddStackExchangeRedisCache` is for production. The `InstanceName` is a prefix. It keeps your keys separate from other apps that share the same Redis server.

## What can go wrong in production

A cache stampede is a classic failure. The cache expires, 100 requests miss at once, and all hit the database. The database falls over. Know the name and the risk.

Stale data is the second failure. A price changes, the cache is not cleared, and users buy at the old price. Always clear on write, and test it.

Redis down is the third failure. Catch the error, log it, and go to the database. A slow answer is better than no answer.

Do not cache user data with a shared key. `orders:user-5` must include the user id. A shared key for private data leaks data.

## How to debug it

Add a header: `X-Cache: HIT` or `X-Cache: MISS`. Then you can see in curl if the cache works.

Test in order: first request is a miss, second is a hit, update a product, next request is a miss again with new data. If not, the key, setup, or invalidation is wrong.

Check Redis with `redis-cli`. Run `KEYS products:*` to see your keys. If the key is not there, the write never happened.

## How a senior would review this in a PR

A senior would ask: what is the key? What is the expiry? What clears this cache? What happens if Redis is down? Is private data in a shared key?

A senior would check that the write path clears the cache, and that the cache does not store a huge object.

A senior would reject a PR that caches without an expiry, caches a secret, or uses a vague key such as `data`.

## Common mistakes

- Caching without an expiry time. The data stays forever.
- Forgetting to clear the cache after a create, update, or delete.
- Using the same key for different users. This leaks private data.
- Treating a cache as a database. The database is the source of truth. Always.
- Using Redis directly, with no interface. Then you cannot test without Redis.
- Not handling a Redis failure. One down server should not take down your API.

Cache is a speed tool, not a storage tool. The database is always right. Clear the fast copy when the truth changes.

---

← Previous: [Roles and Authorization](02-roles-authorization.md) | [Next: Background Jobs →](04-background-jobs.md) | [↑ Level contents](../README.md)
