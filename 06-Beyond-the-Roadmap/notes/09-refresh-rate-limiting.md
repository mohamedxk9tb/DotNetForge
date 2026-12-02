# 09 — Refresh Endpoint Rate Limiting

## TL;DR

the refresh endpoint turns one stolen token into a live session, so I limit it hard.
I allow 5 refresh tries per minute per client, and I answer over the limit with 429 and a Retry-After header.

## The problem I hit

The refresh endpoint answers yes or no to any token. With no limit, an attacker tries stolen or guessed tokens forever — and a retry loop in my own client can flood the endpoint and trip reuse detection (note 07) for real users.

> ⚠️ **Watch out:** one IP can hide many real users — an office, a NAT, a mobile network. A limit that is too strict locks real users out.

## How it works

I use the fixed-window limiter from Level 4, note 06, with one limiter per IP and no queue. A wrong token still counts: every try costs a permit, good or bad.

```csharp
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, token) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            context.HttpContext.Response.Headers.RetryAfter =
                ((int)retryAfter.TotalSeconds).ToString();
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        context.HttpContext.Response.ContentType = "application/json";
        await context.HttpContext.Response.WriteAsync(
            "{\"Error\":\"Too many requests. Try again later.\"}", token);
    };

    options.AddPolicy("refresh", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

app.UseRateLimiter(); // must run before my endpoints

// The full handler: it calls TokenService.RefreshAsync, and a bad token
// is a 401 — never a 500, never a log line with the token in it.
app.MapPost("/auth/refresh", async (RefreshRequest request, TokenService tokens, CancellationToken ct) =>
{
    try
    {
        var (access, refresh) = await tokens.RefreshAsync(request.RefreshToken, ct);
        return Results.Ok(new { AccessToken = access, RefreshToken = refresh });
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Json(new { Error = "Invalid refresh token." }, statusCode: 401);
    }
}).RequireRateLimiting("refresh");

public sealed record RefreshRequest(string RefreshToken);
```

- `RateLimitPartition` makes one limiter per IP, so one bad client never blocks everyone.
- `QueueLimit = 0` means a request over the limit fails at once instead of waiting.

> 💡 **Why this matters:** reuse detection kills the family on the first reuse after the grace period. The limiter only slows the flood to 5 tries a minute — it does not stop a false theft alarm. One retry with an old token still trips reuse detection, limiter or not. What stops the false alarm is the client keeping only the newest token (note 06) plus the 10-second grace period (note 07).

## What can go wrong

- **No Retry-After on 429.** Good clients cannot back off cleanly. I always send the header.
- **In-memory counts, many servers.** Each server has its own count, so the attacker gets 5 tries per server. For many servers, I use a shared store such as Redis.
- **Behind a proxy.** Every user looks like the proxy IP, so one user can block everyone. I configure forwarded headers first.

## When to use it

| Situation | My call |
|---|---|
| Refresh, login, password reset | Strict: 5 per minute per IP. |
| Public reads | Loose: 100 per minute per IP — see Level 4, note 06. |
| Many servers | A shared store (Redis), not in-memory counts. |
| A smoother limit, no boundary burst | Sliding window: it counts requests in the last 60 seconds, moving with time, so there is no burst at the minute edge. |

## Try it

1. I send 6 refresh requests in 10 seconds with a bad token. The 6th returns 429.
2. I check the 429 carries a Retry-After header, with seconds to wait.
3. I fire 6 refresh requests at once and check that exactly one of them is the 6th permit — the rest answer 429 with Retry-After. Two tabs is not a limiter test: the limiter counts tries, and a double refresh is a note 07 question, not a note 09 one.

```bash
# 6 parallel refreshes with a bad token: the 6th must be 429.
for i in 1 2 3 4 5 6; do
  curl -s -o /dev/null -w "%{http_code}
" -X POST http://localhost:5000/auth/refresh     -H "Content-Type: application/json"     -d '{"refreshToken":"bad-token"}' &
done
wait
# Then one more, to read the Retry-After header:
curl -s -i -X POST http://localhost:5000/auth/refresh   -H "Content-Type: application/json"   -d '{"refreshToken":"bad-token"}' | grep -i "retry-after"
```
4. I check that no token appears in any log line.

> 📌 **Remember:** the limiter is a seatbelt, not the lock. It slows attackers down; reuse detection (note 07) is what kills a stolen family.

## Exit checklist

- [ ] The refresh endpoint returns 429 after 5 tries per minute per IP.
- [ ] The 429 carries a Retry-After header.
- [ ] The limit is per IP, and I know what happens behind a proxy or NAT.
- [ ] No token appears in any log line.

---

← Previous: [Refresh Token Reuse Detection](07-refresh-token-reuse-detection.md) | [Next: Resources — books and courses →](../../resources.md) | [↑ Appendix contents](../README.md)

Official docs: [Rate limiting middleware in ASP.NET Core — Microsoft Learn](https://learn.microsoft.com/en-us/aspnet/core/performance/rate-limit)

Task: [task6.md](../tasks/task6.md)
