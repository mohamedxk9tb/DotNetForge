// Example 05 — Performance and Observability
// One timing middleware (one log line per request) plus a before/after
// demo of the N+1 query problem. Register the middleware in Program.cs:
// app.UseMiddleware<RequestTimingMiddleware>();

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

// Times every request and logs one structured line, even on failure.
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
    // Bad: N+1 query — one call per id, inside a loop.
    public static List<string> GetNamesSlow(List<int> ids, Func<int, string> loadOne)
    {
        var names = new List<string>();
        foreach (var id in ids)
        {
            names.Add(loadOne(id));
        }
        return names;
    }

    // Good: one call for all ids, then map in memory.
    // TryGetValue skips a missing id instead of crashing with KeyNotFoundException.
    public static List<string> GetNamesFast(
        List<int> ids, Func<List<int>, Dictionary<int, string>> loadMany)
    {
        var byId = loadMany(ids);
        return ids.Where(id => byId.TryGetValue(id, out _))
                  .Select(id => byId[id])
                  .ToList();
    }

    // Paging: never return an unbounded list.
    public static List<T> Page<T>(List<T> items, int page, int pageSize)
    {
        var size = Math.Clamp(pageSize, 1, 50);
        var number = Math.Max(page, 1);
        return items.Skip((number - 1) * size).Take(size).ToList();
    }
}
