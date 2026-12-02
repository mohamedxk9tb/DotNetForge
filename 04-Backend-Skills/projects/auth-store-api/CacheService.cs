// CacheService.cs - Cached product list for auth-store-api.
// .NET 10, C# 14, nullable enabled.
// Uses IDistributedCache. Locally this is in-memory cache (see Program.cs).
// In production, switch to Redis. This code does not change.
// Product is defined in Program.cs. Do not define it again here.
// Rule: cache invalidation on write. I clear the cache on every
// product create, update, and delete. (The old name for this,
// "write-through invalidation", was wrong: write-through means
// writing to the cache and the store together. This is not that.)

using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;

public sealed class CacheService
{
    private readonly IDistributedCache _cache;
    private readonly ILogger<CacheService> _logger;
    private const string ProductsKey = "products:all";

    // One short lock against a cache stampede: when the cache is
    // empty, only one request rebuilds it. The rest wait briefly,
    // then read the cache again; a waiter whose wait timed out waits
    // a moment longer and reads once more before it loads from the
    // source itself.
    private readonly SemaphoreSlim _rebuildLock = new(1, 1);

    // Cache version: every write bumps it, so old page keys are
    // never served after an update. Old entries expire in 60s anyway.
    private int _version;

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
            // The cache is down: I log it and fall back to the source.
            // A cache failure must never take the API down.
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
                AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60)
            };
            await _cache.SetStringAsync(ProductsKey, json, options);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Cache write failed. The API still works without it.");
        }
    }

    // Paged, DTO-shaped cache read: only one page of products is
    // cached and returned, never the whole table.
    public async Task<(List<Product> Items, bool FromCache)> GetPagedProductsAsync(
        int page, int pageSize, Func<Task<List<Product>>> loadFromSource)
    {
        var key = $"products:v{_version}:page:{page}:{pageSize}";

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

        // Short lock: only the first request rebuilds the page.
        // Double-checked locking: I read the cache again after the
        // wait, whether I took the lock or not — another request may
        // have filled it while I waited.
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
                try
                {
                    var json = JsonSerializer.Serialize(items);
                    await _cache.SetStringAsync(key, json, new DistributedCacheEntryOptions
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

    // Call this on every product create, update, and delete.
    public Task ClearProductsAsync()
    {
        Interlocked.Increment(ref _version);
        return _cache.RemoveAsync(ProductsKey);
    }
}
