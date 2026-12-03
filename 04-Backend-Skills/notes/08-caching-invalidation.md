# 08 — Caching: Invalidation and Stampedes

## TL;DR

A cache is only safe if I clear it on every write and stop 100 requests rebuilding it at once. I clear on write, I lock the rebuild, and I inspect keys with `SCAN`, never `KEYS`.

## The problem I hit

I added a cache and the home page got fast. Then a price changed, and users bought at the old price for hours — my write path never cleared the cache. When I fixed that, the cache expired and 200 users hit the database at once. Two bugs, one note: stale data and the stampede.

## How it works

### Clear on write

I clear the cache on every product create, update, and delete. The 60-second expiry is only a safety net, so even a missed clear goes stale for at most one minute.

"write-through" means writing to the cache and the store together — a different pattern from clearing on write.

```csharp
// CacheService: the write path bumps the version in the key.
// The bump kills every paged key at once; the Remove clears the one
// unpaged key. This is the real code from the auth-store-api CacheService.
private const string VersionKey = "products:version"; // next to the _cache field from note 03.

public async Task ClearProductsAsync()
{
    // A plain GET then SET in the shared store, not an atomic bump:
    // two writes at once can read the same version and lose one bump.
    // I accept that: the 60s TTL bounds the damage, and it keeps the
    // code free of a Redis-only Lua script, so it still runs on
    // in-memory cache in dev.
    var version = await GetVersionAsync();
    await _cache.SetStringAsync(VersionKey, (version + 1).ToString(),
        new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60)
        });
    await _cache.RemoveAsync("products:all");
}

app.MapPut("/products/{id:int}", async (int id, Product product,
    CacheService cache) =>
{
    products[id] = product;
    await cache.ClearProductsAsync();
    return Results.Ok(product);
});
```

With many pages, one key per page is a trap: I must delete them all. Instead I put a version in the key — `products:v3:page:2:20` — and I bump the version on write in the shared store, so a write on any server kills every old page. The bump is a plain GET then SET: two writes at once can lose one bump, and the 60s expiry caps that staleness. Every old key dies on its own. No delete loop, no missed page.

```csharp
// Do not do this: with many pages, I would have to delete them all,
// and one missed page serves stale data. (distributedCache here is
// the IDistributedCache, not the CacheService.)
await distributedCache.RemoveAsync("products:page:1:20");
```

> 💡 **Why this matters:** a version in the key clears every page at once. I bump `v3` to `v4` on write, in the shared store, and every old key dies on its own. No `SCAN`, no delete loop.

### The stampede: one rebuild, not 200

A cache stampede is a classic failure. The cache expires, 100 requests miss at once, and all hit the database. The short lock in note 03 stops that: one request rebuilds, and the rest wait up to 2 seconds and read the cache again before they rebuild — double-checked locking. A waiter whose wait timed out waits briefly and reads once more, and only loads from the source when the cache is still empty. If the rebuild fails, the lock is released and the next request tries again — a failed rebuild never poisons the lock, and a failed cache write never becomes a 500, because note 03 wraps the `Set` in `try/catch`.

## What can go wrong

- Stale data: a price changes, the cache is not cleared, and users buy at the old price. I always clear on write, and I test it.
- A rebuild that fails while 100 requests wait: they all fall back to the database at once. My lock has a timeout, and note 03 keeps the API up: a failed cache read falls back to the source, and a failed cache write is logged while the loaded items are still returned.
- A lock held too long: the rebuild waits on a slow database while requests pile up. I keep the lock short and the rebuild to one page.

> ⚠️ **Watch out:** after I switch to Redis, I inspect my keys with `SCAN 0 MATCH products:* COUNT 100` in `redis-cli` — never `KEYS products:*`. `KEYS` blocks the whole Redis server while it scans every key, and on a busy production server that is an outage I caused myself.

## When to use it

| Situation | My choice |
|---|---|
| A write path I control | Clear on write, expiry as a safety net |
| Many pages, one list | A version in the key, bumped on write |
| Cache expires under load | A short rebuild lock, with a timeout |
| I must inspect keys | `SCAN`, never `KEYS` |

## Try it

1. I update a product price. The next request is a miss again, with the new price.
2. I expire the cache, then I send 20 requests at once. Only one rebuilds — the rest read the fresh cache.
3. After I switch to Redis, I run `SCAN 0 MATCH products:* COUNT 100` in `redis-cli` and check my keys are there.

> 📌 **Remember:** the database is the source of truth. Always. I clear the fast copy when the truth changes.

## Exit checklist

- [ ] Every write path clears the cache, and a test proves it.
- [ ] A version in the key, or an exact key list — never a delete loop I can miss.
- [ ] The rebuild lock is short, with a timeout, and a failed rebuild never poisons it.
- [ ] I inspect keys with `SCAN`, never with `KEYS`.

---

← Previous: [Caching with Redis](03-caching-redis.md) | [Next: Background Jobs →](04-background-jobs.md) | [↑ Level contents](../README.md)

Task: [task3.md](../tasks/task3.md) | Example: [03-caching-redis.cs](../examples/03-caching-redis.cs)
