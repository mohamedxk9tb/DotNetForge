# 05 — Performance and Observability

## TL;DR

I make it fast, and I make it visible when it is slow.
I measure first, fix the biggest bottleneck, then measure again — one change at a time.

## The problem I hit

My shop API was fast in testing. On launch day, 500 users opened it at once; the product list took 8 seconds. The logs had thousands of lines, none naming the slow endpoint. More servers — still slow. Caching — now users saw old prices.

The real problem was a missing index: one query scanned 100,000 rows per request, unmeasured. Performance is making it fast; observability is knowing where it is slow and proving it.

> ⚠️ **Watch out:** I never log passwords, tokens, or card numbers. A log line with a secret leaks into every log file forever.

## How it works

I start with basic logs plus simple metrics: one log line per request: Id, method, path, time, status. I watch four signals: latency (how slow a request is), traffic (how many arrive), errors (how many fail), saturation (how full the machine is).

Level 2 taught middleware as a lambda. A middleware class is the same idea in a class: the constructor takes the next step and its services, and `InvokeAsync` runs for every request. A lambda is shorter, a class easier to test.

```csharp
public sealed class RequestTimingMiddleware(RequestDelegate next, ILogger<RequestTimingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        // I reuse the request Id from Items["RequestId"], set by the
        // request-ID middleware in Level 2, note 02. I only make one
        // when none exists yet, so one request keeps one Id everywhere.
        var requestId = context.Items["RequestId"] as string
            ?? Guid.NewGuid().ToString("N")[..8];
        // If next() throws, the client gets a 500 from the error handler,
        // but Response.StatusCode is still the default 200 here — so I
        // log 500 myself instead of recording a 200 for a failed request.
        var failed = false;
        try
        {
            await next(context);
        }
        catch
        {
            failed = true;
            throw;
        }
        finally
        {
            stopwatch.Stop();
            logger.LogInformation(
                "Request {RequestId} {Method} {Path} finished in {ElapsedMs}ms with status {StatusCode}",
                requestId, context.Request.Method, context.Request.Path,
                stopwatch.ElapsedMilliseconds, failed ? 500 : context.Response.StatusCode);
        }
    }
}

public static class PerformanceExamples
{
    // A counter makes the N+1 visible: one increment per database call.
    public static class CallCounter
    {
        public static int Calls;
        public static void Reset() => Calls = 0;
    }

    // Bad: N+1 query, one query per id, inside a loop.
    public static List<string> GetNamesSlow(List<int> ids, Func<int, string> loadOne)
    {
        var names = new List<string>();
        foreach (var id in ids)
        {
            CallCounter.Calls++;
            names.Add(loadOne(id));
        }
        return names;
    }

    // Good: one query for all ids, then map in memory.
    // TryGetValue skips a missing id instead of crashing with KeyNotFoundException.
    public static List<string> GetNamesFast(
        List<int> ids, Func<List<int>, Dictionary<int, string>> loadMany)
    {
        CallCounter.Calls++;
        var byId = loadMany(ids);
        return ids.Where(id => byId.TryGetValue(id, out _))
                  .Select(id => byId[id])
                  .ToList();
    }
}
```

Register it in `Program.cs` with `app.UseMiddleware<RequestTimingMiddleware>();` and add a `/health` endpoint.

The walkthrough:

- A short `requestId` goes in every log line, from `Items["RequestId"]` (Level 2, note 02) — not one I make up here.
- If `next` throws, I log 500, not 200 — the client gets a 500.
- The counter proves the fix: for 100 ids it reads 100 before and 1 after.
- The `finally` block runs even when the request throws, so a slow failure still counts.
- `GetNamesSlow` is the N+1 problem: 100 ids, 100 database calls.
- `GetNamesFast` makes one call with all ids, then maps in memory — one round trip instead of 100 — and `TryGetValue` skips missing ids instead of crashing.

> 💡 **Why this matters:** the slowest 5 percent cause most of the pain. I sort my logs by time and fix the worst first.

## What can go wrong

- **N+1 queries.** The most common EF Core bug: a loop loading one row at a time. I fix it with `Include` or one query with `Where(id => ids.Contains(id))`.
- **Missing index.** A query filters by `CustomerId` with no index, so the database scans the table — I add one.
- **Unbounded results.** An endpoint returns all 100,000 products, no paging. I page with `OrderBy` first, then `Skip` and `Take(20)` — paging without an order is not stable.
- **Cache stampede.** The cache expires and 1000 requests hit the database. I refresh it in the background before expiry. When it does expire, only one request rebuilds it: the first takes the lock and reloads, the rest wait, then read the fresh cache (Level 4, note 03).
- **Blocking on async code.** `.Result` and `.Wait()` block the thread until the task finishes — on ASP.NET Core that can deadlock the request. I `await` all the way up.

## When to use it

| Situation | My call |
|---|---|
| One small API, no traffic yet | Basic logs, metrics, a health endpoint. |
| Slow endpoint in production | I measure first, then I fix. Never guess. |
| Many services, one request crosses all of them | Full observability: logs, metrics, tracing. |
| Data that can be stale, with a short expiry | I do NOT cache live price or stock; I cache only data that can safely be stale, with a short expiry. A price cached past its safe window is a bug. |

## Try it

1. I add the timing middleware, call one endpoint 5 times, and note the times.
2. I write the N+1 version on purpose, read the counter (100 calls for 100 ids), then fix it with one batched call.
3. I measure again, 5 times, and write the before-and-after numbers down.
4. I add paging (`?page=1&pageSize=20`, max 50) to every list endpoint.

> 📌 **Remember:** I do not rewrite a fast endpoint. I measure first: the slowest endpoint, the missing index, the query in a loop. That is where time goes.

## Exit checklist

- [ ] One log line per request: request Id, time, status.
- [ ] No query inside a loop, no endpoint without paging.
- [ ] No `.Result` or `.Wait()` in my code.
- [ ] I have before-and-after numbers for every fix.

---

← Previous: [Docker and Deployment](04-docker-deployment.md) | [Next: Production Checklist →](06-production-checklist.md) | [↑ Level contents](../README.md)

Official docs: [Logging in .NET — Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/core/extensions/logging)

Task: [task5.md](../tasks/task5.md) | Example: [05-performance-observability.cs](../examples/05-performance-observability.cs)
