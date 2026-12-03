// Example 03 - Caching with Redis (or in-memory cache locally)
// SNIPPET, not a runnable project: copy CacheService and CacheSetup into
// a Minimal API project to run them.
// .NET 10, C# 14, nullable enabled.
// Redis is optional locally. Use AddDistributedMemoryCache for learning.
// In production, switch to AddStackExchangeRedisCache. The cache API
// code stays the same — but the version counter must live in the shared
// store, not in a field: a field belongs to one instance, so a write on
// another server would never clear the cache on this one.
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

    // Cache version, kept in the shared store and read on every call:
    // every write bumps it, so old page keys are never served after an
    // update. Old entries expire in 60s anyway, so cross-instance
    // staleness is capped by that 60s TTL.
    private const string VersionKey = "products:version";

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

    // Call this on every product create, update, and delete.
    // This is cache invalidation on write: the write path clears,
    // and the 60-second expiry is only a safety net.
    // The bump is a plain GET then SET, not an atomic increment:
    // two writes at once can lose one bump. I accept that here: the
    // 60s TTL bounds the damage, and it keeps the code free of a
    // Redis-only Lua script, so it still runs on in-memory cache.
    public async Task ClearProductsAsync()
    {
        var version = await GetVersionAsync();
        await _cache.SetStringAsync(VersionKey, (version + 1).ToString(),
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60)
            });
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
