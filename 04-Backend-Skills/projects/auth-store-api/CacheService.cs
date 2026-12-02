// CacheService.cs - Cached product list for auth-store-api.
// .NET 10, C# 14, nullable enabled.
// Uses IDistributedCache. Locally this is in-memory cache (see Program.cs).
// In production, switch to Redis. This code does not change.
// Product is defined in Program.cs. Do not define it again here.

using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;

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
