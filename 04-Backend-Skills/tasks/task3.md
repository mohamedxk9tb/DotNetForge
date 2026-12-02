# Task 3 — Cache the Product List

**Note:** `notes/03-caching-redis.md` (and `notes/08-caching-invalidation.md` for invalidation and stampedes)
**Example:** `examples/03-caching-redis.cs`
**Time:** 45-60 minutes

## Goal

Make `GET /products` fast with a cache. First request reads the database. Second request reads the cache. After a product update, the next read shows the new data.

## Steps

1. Start from your store API with a product list (in-memory list or EF Core).
2. Add `AddDistributedMemoryCache()` in `Program.cs`. This is the local stand-in for Redis.
3. Create `CacheService` with `GetProductsAsync`, `SetProductsAsync`, and `ClearProductsAsync`. Use the key `products:all` and a 60-second expiry.
4. Change `GET /products`: check the cache first. On a miss, read the database, store the result, and return it. On a hit, return the cached list.
5. Add a response header `X-Cache: HIT` or `X-Cache: MISS` so you can see the cache working.
6. Call `ClearProductsAsync()` in `POST /products`, `PUT /products/{id}`, and `DELETE /products/{id}`.
7. Test in order: GET (miss), GET (hit), update a product price, GET (miss with new price), GET (hit with new price).
8. Optional: install Redis locally and switch to `AddStackExchangeRedisCache`. First add the package and the connection setting, then change the setup — the endpoint code must not change.
   - Run Redis with Docker: `docker run -d -p 6379:6379 redis:7-alpine`
   - `dotnet add package Microsoft.Extensions.Caching.StackExchangeRedis`
   - Set `Redis:Connection` in config (for example, `localhost:6379`).

## Acceptance Criteria

- [ ] First `GET /products` returns `X-Cache: MISS`.
- [ ] Second `GET /products` returns `X-Cache: HIT` with the same data.
- [ ] After an update, the next `GET /products` is a miss and shows the new price.
- [ ] Cache expiry is 60 seconds, set in code.
- [ ] Cache key is clear: `products:all`.
- [ ] No private user data is stored under a shared key.
- [ ] If you switch to Redis, the endpoint code does not change.

## My Review Checklist

- [ ] What clears this cache? Is it called on every write path?
- [ ] What is the expiry, and why that number?
- [ ] What happens if the cache is down? Does the API still work?
- [ ] Is the cached data small? Is it a DTO, not a tracked entity?
- [ ] Is there a test that proves invalidation works after an update?
- [ ] Could two users see each other's data through a shared key?
