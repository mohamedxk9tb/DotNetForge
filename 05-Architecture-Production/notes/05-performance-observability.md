# 05 — Performance and Observability

Performance and Observability: make it fast, and make it visible when it is slow.

## The real problem

Your shop API is fast in testing. On launch day, 500 users open it at once. The product list takes 8 seconds. The logs have thousands of lines, but none say which endpoint is slow. You add servers. Still slow. You add caching. Now users see old prices. The real problem was a missing index: one query scanned 100,000 rows per request. No one measured it. Performance is making it fast. Observability is knowing where it is slow, and proving your fix worked.

## Options

**Option A: No measurement, fix by guessing.** Sometimes it helps, often it does not, and you cannot prove what worked. This is the most expensive option in the long run.

**Option B: Basic logs + simple metrics.** Log each request with time, status, and endpoint. Track requests and errors per minute and the slowest endpoints. Add a health check. This is enough for most apps.

**Option C: Full observability — logs, metrics, and tracing.** With Prometheus and OpenTelemetry, you can follow one request across the API, database, and payment service. Use it when you have many services.

## Trade-offs

Measurement has a cost. Too many logs slow the app, fill the disk, and can leak personal data. Log the useful fields: request Id, endpoint, time, status code. Never log passwords, tokens, or card numbers. Caching is a trade-off too: a cached price that is 10 minutes old is a bug, not a feature. Cache only data that can be stale, with a short expiry. Do not rewrite a fast endpoint. Measure first: the slowest 5 percent of requests cause most of the pain. For a single small API, skip full tracing; basic logs and metrics are enough.

## The senior decision and why

A senior picks Option B first, and grows into Option C when the system grows. Start with structured logs, a few key metrics, and a health endpoint. Watch the four golden signals: latency, traffic, errors, and saturation. The rule: measure, fix the biggest bottleneck, then measure again, one change at a time. For caching: cache a read result at the edge, not a business object, and always have a way to turn the cache off fast.

## Code

```csharp
using System.Diagnostics;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

public sealed class RequestTimingMiddleware(RequestDelegate next, ILogger<RequestTimingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        var requestId = Guid.NewGuid().ToString("N")[..8];
        try
        {
            await next(context);
        }
        finally
        {
            stopwatch.Stop();
            logger.LogInformation(
                "Request {RequestId} {Method} {Path} finished in {ElapsedMs}ms with status {StatusCode}",
                requestId, context.Request.Method, context.Request.Path,
                stopwatch.ElapsedMilliseconds, context.Response.StatusCode);
        }
    }
}

public static class PerformanceExamples
{
    // Bad: N+1 query — one query per product, inside a loop
    public static List<string> GetNamesSlow(List<int> ids, Func<int, string> loadOne)
    {
        var names = new List<string>();
        foreach (var id in ids)
            names.Add(loadOne(id));
        return names;
    }

    // Good: one query for all ids, then map in memory
    public static List<string> GetNamesFast(List<int> ids, Func<List<int>, Dictionary<int, string>> loadMany)
    {
        var byId = loadMany(ids);
        return ids.Select(id => byId[id]).ToList();
    }
}
```

Register it in `Program.cs` with `app.UseMiddleware<RequestTimingMiddleware>();`, and add a `/health` endpoint.

## Line-by-line walkthrough

- `RequestTimingMiddleware` is the standard middleware shape. `Stopwatch` starts before the request and is cheap and accurate.
- A short `requestId` goes in every log line for that request, so you can follow it.
- `await next(context)` runs the rest of the pipeline. The timer covers all of it.
- The `finally` block runs even when the request throws. A slow failing request still counts.
- `logger.LogInformation` writes one structured line: method, path, time, status.
- `GetNamesSlow` is the N+1 problem: 100 ids make 100 database calls.
- `GetNamesFast` makes one call with all ids, then maps in memory. One round trip instead of 100.

## What can go wrong in production

- **N+1 queries.** The most common EF Core bug: a loop that loads one row at a time. Fix it with `Include`, or one query with `Where(id => ids.Contains(id))`.
- **Missing index.** A query filters by `CustomerId` with no index, so the database scans the whole table. Add the index.
- **Unbounded results.** An endpoint returns all 100,000 products with no paging. Always page with `Take(20)` and `Skip`.
- **Sync over async.** `.Result` or `.Wait()` can deadlock. Always `await`.
- **Log flood.** A stack trace on every request fills the disk. Log errors once.
- **Cache stampede.** The cache expires and 1000 requests hit the database at once. Refresh it in the background before it expires.

## How to debug it

Start with the slowest endpoint: sort logs by time taken and fix the top one first. Reproduce it with real data size: fast with 10 rows can be slow with 100,000. In EF Core, turn on logging in dev only with `options.LogTo(Console.WriteLine)`. Count the queries: 50 queries for one request is an N+1 bug. Use `Stopwatch` or a profiler. Do not guess; measure. Check the database too: run the slow query by hand and look at the plan. A missing index shows up there, not in C#. For leaks, watch memory over time: a healthy app is flat, a leaking app grows until it restarts.

## How a senior would review this in a PR

- Does the PR add a query inside a loop? Ask for one batched query.
- Does a list endpoint have paging, with `Take`, `Skip`, and a max page size?
- Does the PR log personal data? Passwords, tokens, and card numbers must never appear in logs.
- Is there one log line per request, not per loop item? One line per item is a flood.
- Is there a metric or log for the new feature? An endpoint without timing is invisible.
- Does the PR use `.Result` or `.Wait()`? Ask for `await`.
- Is the cache expiry clear? A cache with no expiry is a bug that waits.

## Common mistakes

1. **Optimizing without measuring.** Rewriting a fast endpoint while the real bottleneck is a missing index.
2. **Caching everything.** A cached price, stock count, or permission is a real bug when stale.
3. **Returning all rows.** No paging works in dev with 20 rows and dies in production with 200,000.
4. **Logging too much or too little.** Log one line per request, plus errors with context.
5. **Ignoring the database.** Performance work is often database work: indexes, paging, fewer queries. Check the SQL before you rewrite the C#.

---

← Previous: [Docker and Deployment](04-docker-deployment.md) | [Next: Production Checklist →](06-production-checklist.md) | [↑ Level contents](../README.md)
