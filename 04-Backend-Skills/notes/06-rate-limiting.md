# 06 — Rate Limiting

## The real problem

A login endpoint had no limit. A bot tried 10,000 passwords in one hour. It did not guess the password, but the server was busy all day. Real users could not log in.

Another time, a bug in a mobile app called the product list in a loop, 100 times per second. One user took down the API for everyone.

Rate limiting is the fix. It sets a fair limit per client in a time window. Over the limit, the server returns `429`. This protects the server and other users.

## Options

**Option A: Fixed window.** Count requests in a window, such as 100 requests per minute. At the end of the minute, the count resets. Simple and easy to explain. The problem: a burst at the end of one window and the start of the next can double the load.

**Option B: Sliding window.** Count requests in a moving window. Smoother than fixed window, and fairer. Harder to build by hand, but ASP.NET Core supports it.

**Option C: Token bucket.** Each client has a bucket of tokens. Each request takes one token. Tokens refill slowly. This allows short bursts but limits the long-term rate. Good for APIs that need bursts, such as a search box. More complex to explain.

## Trade-offs

Fixed window is simple, but it allows bursts at the boundary. Sliding window is fairer, but it needs more state. Token bucket is flexible, but it is harder to tune.

For login, a strict limit is best: 5 tries per minute per IP. For a public read endpoint, 100 per minute is fine. Different endpoints need different limits.

## The senior decision and why

Use the built-in rate limiter in ASP.NET Core 8. Use a fixed window for login: 5 requests per minute per IP. Use a looser fixed window for general API calls: 100 requests per minute per IP. Return `429` with a `Retry-After` header when the limit is hit.

Why built-in? It is tested and needs no extra library. Why per IP? It is simple. One warning: many users behind one NAT share one IP, so keep the general limit loose and only login strict.

## Code

```csharp
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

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

## Line-by-line walkthrough

`AddRateLimiter` registers the limiter. `RejectionStatusCode = 429` is the standard code for "too many requests".

`AddPolicy("login", ...)` creates a named policy. Apply it with `RequireRateLimiting("login")`.

`RateLimitPartition.GetFixedWindowLimiter` makes one limiter per IP. Each IP gets its own count. Without a partition, one bad user would block everyone.

`PermitLimit = 5` and `Window = TimeSpan.FromMinutes(1)` mean 5 requests per minute. After 5, the next request gets `429`.

`QueueLimit = 0` means no waiting queue. A request over the limit fails at once. `app.UseRateLimiter()` must run before your endpoints.

`RequireRateLimiting("general")` on a read endpoint protects the database from a loop bug.

## What can go wrong in production

A limit that is too strict blocks good users. A shared office IP can send many good users from one IP. Watch the `429` rate.

A limit that is too loose does nothing. Rate limiting is one layer. Add CAPTCHA, account lockout, and alerting for login abuse.

Rate limiting in memory does not work across many servers. Each server has its own count. For many servers, use a shared store such as Redis.

## How to debug it

Test with a loop. Send 6 login requests in 10 seconds. The first 5 should pass, the 6th should return `429`. If all 6 pass, the policy is not applied.

Check the headers. Look for `Retry-After`. It tells you how many seconds to wait. If it is missing, your client cannot back off cleanly.

Check the IP. Behind a proxy, you must configure forwarded headers, or every user will look like the proxy IP.
Log `429` responses. A sudden rise in `429` is a signal: either an attack, or a bug in your own client.

## How a senior would review this in a PR

A senior would ask: what is the limit, and why that number? Which endpoints are strict, and which are loose? Is the key IP or user id? What happens behind a proxy? Is there a test that sends 6 requests and expects a `429`?

A senior would check that login, password reset, and register are all limited. A senior would also check that the limit does not break a normal user flow, such as a user who logs in twice by mistake.

A senior would reject a PR that adds a rate limiter with no test, or that uses one global limit for every endpoint, or that returns `429` with no `Retry-After` and no log.

## Common mistakes

- No rate limit on login, register, or password reset. These are the first targets for bots.
- One shared limit for all users. One bad user blocks everyone.
- A limit so high it never triggers. A limit of 10,000 per minute is not a limit.
- Forgetting `UseRateLimiter()` or putting it after the endpoints.
- Returning a vague error with no `Retry-After`. Good clients need to know when to retry.
- Thinking rate limiting alone stops abuse. It slows abuse. You still need strong passwords, lockout, monitoring, and alerts.

Rule to remember: rate limiting is a seatbelt, not a wall. It protects good users from bad traffic, and it buys you time to find and block the real attack.

---

← Previous: [File Upload](05-file-upload.md) | [Next: Clean Architecture →](../../05-Architecture-Production/notes/01-clean-architecture.md) | [↑ Level contents](../README.md)
