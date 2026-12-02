// Example 03 - Caching with Redis (or in-memory cache locally)
// .NET 10, C# 14, nullable enabled.
// Redis is optional locally. Use AddDistributedMemoryCache for learning.
// In production, switch to AddStackExchangeRedisCache. This code does not change.

using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;

public sealed record Product(int Id, string Name, decimal Price);

public sealed class CacheService
{
    private readonly IDistributedCache _cache;
    private const string ProductsKey = "products:all";

    public CacheService(IDistributedCache cache)
    {
        _cache = cache;
    }

    public async Task<List<Product>?> GetProductsAsync()
    {
        var json = await _cache.GetStringAsync(ProductsKey);
        if (json is null) return null;
        return JsonSerializer.Deserialize<List<Product>>(json);
    }

    public async Task SetProductsAsync(List<Product> products)
    {
        var json = JsonSerializer.Serialize(products);
        var options = new DistributedCacheEntryOptions
        {
            // Hard expiry: stale for at most 60 seconds.
            AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60)
        };
        await _cache.SetStringAsync(ProductsKey, json, options);
    }

    // Call this on every product create, update, and delete.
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
        // builder.Services.AddStackExchangeRedisCache(options =>
        // {
        //     options.Configuration = builder.Configuration["Redis:Connection"];
        //     options.InstanceName = "Store_";
        // });

        builder.Services.AddSingleton<CacheService>();
    }
}
