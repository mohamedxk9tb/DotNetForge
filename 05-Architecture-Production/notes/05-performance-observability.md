# 05 — Performance and Observability

**TL;DR:** I make it fast, and I make it visible when it is slow.
I measure first, I fix the biggest bottleneck, then I measure again — one change at a time.

## The problem I hit

My shop API was fast in testing. On launch day, 500 users opened it at once and the product list took 8 seconds. The logs had thousands of lines, but none said which endpoint was slow. I added servers. Still slow. I added caching. Now users saw old prices.

The real problem was a missing index: one query scanned 100,000 rows per request. No one measured it. Performance is making it fast. Observability is knowing where it is slow, and proving my fix worked.

> ⚠️ **Watch out:** I never log passwords, tokens, or card numbers. A log line with a secret is a leak that lives in every log file forever.

## How it works

I start with basic logs plus simple metrics: one log line per request, with a request Id, method, path, time, and status. I watch four signals: latency, traffic, errors, and saturation.

```csharp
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
    // Bad: N+1 query — one query per id, inside a loop.
    public static List<string> GetNamesSlow(List<int> ids, Func<int, string> loadOne)
    {
        var names = new List<string>();
        foreach (var id in ids)
            names.Add(loadOne(id));
        return names;
    }

    // Good: one query for all ids, then map in memory.
    // TryGetValue skips a missing id instead of crashing with KeyNotFoundException.
    public static List<string> GetNamesFast(
        List<int> ids, Func<List<int>, Dictionary<int, string>> loadMany)
    {
        var byId = loadMany(ids);
        return ids.Where(id => byId.TryGetValue(id, out _))
                  .Select(id => byId[id])
                  .ToList();
    }
}
```

Register it in `Program.cs` with `app.UseMiddleware<RequestTimingMiddleware>();`, and add a `/health` endpoint.

The walkthrough, in short:

- A short `requestId` goes in every log line for that request, so I can follow it.
- The `finally` block runs even when the request throws. A slow failing request still counts.
- `GetNamesSlow` is the N+1 problem: 100 ids make 100 database calls.
- `GetNamesFast` makes one call with all ids, then maps in memory. One round trip instead of 100. I use `TryGetValue` because a missing id must be skipped, not crash the whole request.

> 💡 **Why this matters:** the slowest 5 percent of requests cause most of the pain. I sort my logs by time taken and fix the top one first.

## What can go wrong

- **N+1 queries.** The most common EF Core bug: a loop that loads one row at a time. I fix it with `Include`, or one query with `Where(id => ids.Contains(id))`.
- **Missing index.** A query filters by `CustomerId` with no index, so the database scans the whole table. I add the index.
- **Unbounded results.** An endpoint returns all 100,000 products with no paging. I always page with `Take(20)` and `Skip`.
- **Cache stampede.** The cache expires and 1000 requests hit the database at once. I refresh it in the background before it expires.

## When to use it

| Situation | My call |
|---|---|
| One small API, no traffic yet | Basic logs + metrics + a health endpoint. |
| Slow endpoint in production | I measure first, then I fix. I never optimize by guessing. |
| Many services, one request crosses all of them | Full observability: logs, metrics, and tracing. |
| Data that can be stale, with a short expiry | I cache it. A cached price or stock count is a bug, not a feature. |

## Try it

1. I add the timing middleware and call one endpoint 5 times. I write down the times.
2. I write the N+1 version on purpose, count the calls, then I fix it with one batched call.
3. I measure again, 5 times. I write the before and after numbers down.
4. I add paging (`?page=1&pageSize=20`, max 50) to every list endpoint.

> 📌 **Remember:** I do not rewrite a fast endpoint. I measure first: the slowest endpoint, the missing index, the query in a loop — that is where the time goes.

## Exit checklist

- [ ] One log line per request, with request Id, time, and status.
- [ ] No query inside a loop, and no endpoint without paging.
- [ ] No `.Result` or `.Wait()` in my code.
- [ ] I have before and after numbers for every fix I claim.

---

← Previous: [Docker and Deployment](04-docker-deployment.md) | [Next: Production Checklist →](06-production-checklist.md) | [↑ Level contents](../README.md)

Official docs: [Logging in .NET — Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/core/extensions/logging)
