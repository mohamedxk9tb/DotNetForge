# Decision Guide: Caching — When To Cache, When Not To

Caching makes slow things fast by keeping a copy of the answer. It also makes simple things hard, because now you have two copies of the truth.

## When To Cache

| Situation | Why it helps |
|---|---|
| The data rarely changes (categories, settings, catalog fields like name and description) | One slow query becomes one fast read |
| The same query runs 100 times per second | The database gets a break |
| The result is expensive to build (report, big join) | Build once, serve many times |
| The data is public and shared by all users | One copy serves everyone |

## When NOT To Cache

| Situation | Why it hurts |
|---|---|
| The data changes every second (stock, live price, balance) | Users see old numbers, and old numbers cost money — so I cache catalog fields (name, description), never the live stock or price of a product without clear-on-write and a short TTL. The track caches the product list for 60 seconds only because every write clears it |
| The data belongs to one user only (my orders, my profile) | The cache key gets complex, and a leak shows my data to you |
| The query is already fast (one row by ID, with an index) | The cache adds code and bugs for zero gain |
| You cannot answer "when does this copy die?" | If you cannot invalidate it, do not cache it |

## The Two Hard Questions

Before you cache anything, answer these in writing:

1. **How long does this copy live?** (TTL — time to live). 5 minutes? 1 hour? 1 day? Pick a number, not "forever".
2. **What kills this copy early?** When a product price changes, which cache keys must die? If you cannot list them, do not cache it.

There are only two hard things in computer science: cache invalidation and naming things. This guide is about the first one.

## The Flow

```text
Request -> Check cache -> HIT? Return the copy.
                     -> MISS? Read the database, save a copy, return it.
Write   -> Save to the database -> Delete the old copy from the cache.
```

The write must delete the cache copy. If the write forgets, users see old data until the TTL ends. That is the most common caching bug.

![Cache flow](../../assets/caching-flow.svg)

The picture shows the same flow: a request checks the cache first — a hit returns the copy, a miss reads the database and saves a copy — and a write saves to the database, then deletes the old copy.

## Cache Levels (Simple to Advanced)

| Level | What it is | When to use it |
|---|---|---|
| In-memory cache | `IMemoryCache`, lives in your app | One server, simple data, learning |
| Distributed cache (Redis) | Shared by all servers | Many servers, or cache must survive a restart |
| Response caching | The whole HTTP answer is saved | Public pages that rarely change |
| CDN | Static files near the user | Images, CSS, JS, public files |

Start with in-memory cache. Move to Redis when you have more than one server, or when a restart must not empty the cache.

## The Rules

1. **Cache is a speed tool, not a database.** If the cache dies, the app must still work. Slower, but working.
2. **Never cache secrets, passwords, or tokens.**
3. **Never cache one user's data under a shared key.** The key must include the user ID.
4. **Set a TTL on everything.** A cache entry without an expiry is a bug waiting to happen.
5. **Measure before and after.** If the cache does not make it clearly faster, remove it.
6. **Invalidate on write.** The code that changes the data must also clear the cache. Same method, same place.
