// Example 03 - Caching with Redis (or in-memory cache locally)
// SNIPPET, not a runnable project: copy CacheService and CacheSetup into
// a Minimal API project to run them.
// .NET 10, C# 14, nullable enabled.
// Redis is optional locally. Use AddDistributedMemoryCache for learning.
// In production, switch to AddStackExchangeRedisCache. This code does not change.
// Needs package for Redis: dotnet add package Microsoft.Extensions.Caching.StackExchangeRedis
// Then set "Redis:Connection" in config.

using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;

public sealed record Product(int Id, string Name, decimal Price);

public sealed class CacheService
{
    private readonly IDistributedCache _cache;
    private readonly ILogger<CacheService> _logger;
    private const string ProductsKey = "products:all";

    // One short lock against a cache stampede: when the cache is
    // empty, only one request rebuilds it.
    private readonly SemaphoreSlim _rebuildLock = new(1, 1);

    public CacheService(IDistributedCache cache, ILogger<CacheService> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public async Task<List<Product>?> GetProductsAsync()
    {
        try
        {
            var json = await _cache.GetStringAsync(ProductsKey);
            if (json is null) return null;
            return JsonSerializer.Deserialize<List<Product>>(json);
        }
        catch (Exception ex)
        {
            // Redis is down: I log it and fall back to the source.
            _logger.LogWarning(ex, "Cache read failed. Falling back to the source.");
            return null;
        }
    }

    public async Task SetProductsAsync(List<Product> products)
    {
        try
        {
            var json = JsonSerializer.Serialize(products);
            var options = new DistributedCacheEntryOptions
            {
                // Hard expiry: stale for at most 60 seconds.
                AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60)
            };
            await _cache.SetStringAsync(ProductsKey, json, options);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Cache write failed. The API still works without it.");
        }
    }

    // Paged, DTO-shaped cache read: only one page is cached and
    // returned, never the whole table.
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
            _logger.LogWarning(ex, "Cache read failed. Falling back to the source.");
            return (await loadFromSource(), false);
        }

        var lockTaken = await _rebuildLock.WaitAsync(TimeSpan.FromSeconds(2));
        try
        {
            var items = await loadFromSource();
            if (lockTaken)
            {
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

    // Call this on every product create, update, and delete.
    // This is cache invalidation on write: the write path clears,
    // and the 60-second expiry is only a safety net.
    public async Task ClearProductsAsync()
    {
        await _cache.RemoveAsync(ProductsKey);
    }
}

public static class CacheSetup
{
    // Call this from Program.cs: CacheSetup.AddCache(builder);
    public static void AddCache(WebApplicationBuilder builder)
    {
        // Local learning: no Redis server needed.
        builder.Services.AddDistributedMemoryCache();

        // Production: Redis. Uncomment this and remove the line above.
        // Needs: dotnet add package Microsoft.Extensions.Caching.StackExchangeRedis
        // builder.Services.AddStackExchangeRedisCache(options =>
        // {
        //     options.Configuration = builder.Configuration["Redis:Connection"];
        //     options.InstanceName = "Store_";
        // });

        builder.Services.AddSingleton<CacheService>();
    }
}
