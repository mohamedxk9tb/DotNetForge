# 08 — Caching: Invalidation and Stampedes

## TL;DR

A cache is only safe if I clear it on every write and stop 100 requests from rebuilding it at once. I clear on write, I lock the rebuild, and I inspect keys with `SCAN`, never with `KEYS`.

## The problem I hit

I added a cache and the home page got fast. Then a price changed, and users bought at the old price for hours — my write path never cleared the cache. When I fixed that, the cache expired at noon and 200 users hit the database at once. Two bugs, one note: stale data and the stampede.

## How it works

### Clear on write

I clear the cache on every product create, update, and delete. That is called cache invalidation on write — not "write-through invalidation". Write-through means writing to the cache and the store together, which is a different pattern. My rule: the write path clears, and the 60-second expiry is only a safety net, so even a missed clear goes stale for at most one minute.

```csharp
// The write path clears, in the same place that writes.
public async Task ClearProductsAsync(IDistributedCache cache)
{
    // One list, one key: I remove the key I set in note 03.
    await cache.RemoveAsync("products:page:1:20");
}

app.MapPut("/products/{id:int}", async (int id, Product product,
    IDistributedCache cache) =>
{
    products[id] = product;
    await ClearProductsAsync(cache);
    return Results.Ok(product);
});
```

With many pages, one key per page is a trap: I would have to delete them all. Instead I put a version in the key — `products:v3:page:2:20` — and I bump the version on write. Every old key dies on its own. No delete loop, no missed page.

> 💡 **Why this matters:** a version in the key clears every page at once. I bump `v3` to `v4` on write, and every old key dies on its own. No `SCAN`, no delete loop.

### The stampede: one rebuild, not 200

A cache stampede is a classic failure. The cache expires, 100 requests miss at once, and all hit the database. The short lock in note 03 stops that: one request rebuilds, the rest wait up to 2 seconds and read the fresh cache. If the rebuild fails, the lock is released and the next request tries again — a failed rebuild never poisons the lock.

## What can go wrong

- Stale data: a price changes, the cache is not cleared, and users buy at the old price. I always clear on write, and I test it.
- A rebuild that fails while 100 requests wait: they all fall back to the database at once. My lock has a timeout, and the fallback in note 03 keeps the API up.
- A lock held too long: the rebuild waits on a slow database while requests pile up. I keep the lock short and the rebuild to one page.

> ⚠️ **Watch out:** to inspect my keys I run `SCAN 0 MATCH products:* COUNT 100` in `redis-cli` — never `KEYS products:*`. `KEYS` blocks the whole Redis server while it scans every key, and on a busy production server that is an outage I caused myself.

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
3. I run `SCAN 0 MATCH products:* COUNT 100` in `redis-cli` and check my keys are there.

> 📌 **Remember:** the database is the source of truth. Always. I clear the fast copy when the truth changes.

## Exit checklist

- [ ] Every write path clears the cache, and a test proves it.
- [ ] A version in the key, or an exact key list — never a delete loop I can miss.
- [ ] The rebuild lock is short, with a timeout, and a failed rebuild never poisons it.
- [ ] I inspect keys with `SCAN`, never with `KEYS`.

---

← Previous: [Caching with Redis](03-caching-redis.md) | [Next: Background Jobs →](04-background-jobs.md) | [↑ Level contents](../README.md)
