# 06 — Rate Limiting

## TL;DR

I set a fair limit per client in a time window. Over the limit, my server returns `429` with a `Retry-After` header, so a good client knows when to try again.

## The problem I hit

My login endpoint had no limit. A bot tried 10,000 passwords in one hour. It did not guess the password, but the server was busy all day, and real users could not log in. Another time, a bug in a mobile app called the product list in a loop, 100 times per second. One user took down the API for everyone.

## How it works

```csharp
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // I write the Retry-After header myself when a request is
    // rejected. The built-in limiter does not send it on its own,
    // and without it a good client cannot back off cleanly.
    options.OnRejected = async (context, token) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter =
                ((int)retryAfter.TotalSeconds).ToString();
        }
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        context.HttpContext.Response.ContentType = "application/json";
        await context.HttpContext.Response.WriteAsync(
            "{\"Error\":\"Too many requests. Try again later.\"}", token);
    };

    // Strict limit for login: 5 tries per minute per IP.
    options.AddPolicy("login", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    // Loose limit for the general API: 100 per minute per IP.
    options.AddPolicy("general", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 100,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

app.UseRateLimiter();

// Login is strict.
app.MapPost("/login", (LoginRequest request) =>
{
    return Results.Ok(new { Message = "Login checked." });
}).RequireRateLimiting("login");

// Product list is loose.
app.MapGet("/products", () =>
{
    return Results.Ok(new[] { "Book", "Pen" });
}).RequireRateLimiting("general");
```

```mermaid
flowchart TD
    A[Request arrives] --> B{Which policy?}
    B -->|Login| C[5 per minute per IP]
    B -->|Reads| D[100 per minute per IP]
    C --> E{Under the limit?}
    D --> E
    E -->|Yes| F[Allow the request]
    E -->|No| G[429 + Retry-After header]
```

Read the diagram: every request takes the policy for its endpoint — 5 per minute for login, 100 per minute for reads — and a request over its limit gets a 429 with a `Retry-After` header instead of waiting in a queue. The two numbers to remember are 5 for login and 100 for reads.

`AddPolicy("login", ...)` creates a named policy, and `RequireRateLimiting("login")` applies it. `RateLimitPartition.GetFixedWindowLimiter` makes one limiter per IP, so one bad user never blocks everyone. `PermitLimit = 5` and `Window = 1 minute` mean 5 requests per minute, and `QueueLimit = 0` means a request over the limit fails at once instead of waiting. `app.UseRateLimiter()` must run before my endpoints.

Behind a proxy, the client IP is the proxy IP unless I read the forwarded headers — so I configure them first, before the limiter runs:

```csharp
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
});

app.UseForwardedHeaders(); // before UseRateLimiter, so the limiter sees the real IP
```

> 💡 **Why this matters:** I use two different limits because login and reads are different risks. Login gets 5 per minute — a bot's first target. Reads get 100 per minute — loose enough that a normal user never hits it. One global limit for every endpoint would be wrong for both.

## What can go wrong

- A limit that is too strict blocks good users. Many users behind one NAT share one IP, so I keep the general limit loose and only login strict.
- A limit that is too loose does nothing. Rate limiting is one layer, not the whole defence: the next layers (CAPTCHA, account lockout, alerting) are a paper design in the medium problems — I do not build them in this level.
- Rate limiting in memory does not work across many servers. Each server has its own count. For many servers, I use a shared store such as Redis.
- Behind a proxy, I must configure forwarded headers, or every user looks like the proxy IP.

> ⚠️ **Watch out:** a `429` with no `Retry-After` header is a broken contract. I always send the header, and I log `429` responses: a sudden rise is a signal — either an attack, or a bug in my own client.

## When to use it

| Situation | My choice |
|---|---|
| Login, register, password reset | Strict fixed window: 5 per minute per IP |
| Public reads | Loose fixed window: 100 per minute per IP |
| A smoother limit, no boundary burst | Sliding window: it counts requests in the last 60 seconds, moving with time, so there is no burst at the minute edge |
| Short bursts allowed, long-term cap | Token bucket: each client holds a bucket of tokens that refills over time; a request spends one token, and an empty bucket means `429` |

## Try it

1. I send 6 login requests in 10 seconds. The first 5 pass or fail with `401` (a wrong password still counts), the 6th returns `429`.
2. I check the `429` response headers. `Retry-After` must be there, with seconds to wait.
3. I log the `429` responses in my test notes.

> 📌 **Remember:** rate limiting is a seatbelt, not a wall. It protects good users from bad traffic, and it buys me time to find and block the real attack.

## Exit checklist

- [ ] Login is limited. Register and password reset are not built in any level yet — I limit them too if I add them.
- [ ] My `429` carries `Retry-After`, and I log `429` responses.
- [ ] The limit is per IP, and I know what happens behind a proxy or NAT.
- [ ] I have a test that sends 6 requests and expects a `429`.

---

← Previous: [File Download, Storage, and Limits](10-file-download-storage.md) | [Next: Clean Architecture →](../../05-Architecture-Production/notes/01-clean-architecture.md) | [↑ Level contents](../README.md)

Task: [task6.md](../tasks/task6.md) | Example: [06-rate-limiting.cs](../examples/06-rate-limiting.cs)
