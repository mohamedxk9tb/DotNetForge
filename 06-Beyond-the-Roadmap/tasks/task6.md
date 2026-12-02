# Task 6 — Refresh Token Rotation

Related note: [notes/06-refresh-token-rotation.md](../notes/06-refresh-token-rotation.md), [notes/07-refresh-token-reuse-detection.md](../notes/07-refresh-token-reuse-detection.md) and [notes/09-refresh-rate-limiting.md](../notes/09-refresh-rate-limiting.md)

## Goal

Add refresh token rotation with reuse detection to a small auth API. Every refresh returns a new refresh token and kills the old one. By the end, using an old token again revokes the whole token family, and tokens are stored hashed, never in plain text.

## Steps

1. Read `notes/06-refresh-token-rotation.md`.
2. Add a `RefreshToken` table with these fields: token hash, user Id, family Id, expiry date, revoked date, the Id of the token that replaced it, and a `RowVersion` concurrency token (see note 06).
3. Add a login endpoint that creates an access token (15 minutes) and a refresh token (7 days), and stores only the hash of the refresh token.
4. Add a refresh endpoint: it takes a refresh token, checks the hash, revokes the old token, creates a new one in the same family, and returns a new access token plus the new refresh token. The revoke and the save must be one database transaction.
5. Add reuse detection: if a revoked token is presented again, revoke every token in its family and return 401.
6. Test the happy path: log in, refresh once, and check that the old token no longer works and the new one does.
7. Test reuse: log in, refresh to get token B, then present token A again. Check that the whole family is revoked and token B stops working too.
8. Test the double refresh: send two refresh requests at the same time with the same token. Decide what your code does, and write down why a real user must not be logged out by this.
9. Register the services in `Program.cs` before you test anything:

```csharp
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IJwtService, JwtService>();
builder.Services.AddScoped<TokenService>();
```

10. Check your logs: no token, full or partial, may appear in any log line. Check that the refresh endpoint is rate limited with the full limiter from note 09 — one limiter per IP, with a `Retry-After` header on the 429:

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
        await context.HttpContext.Response.WriteAsync(
            "Too many requests. Try again later.", token);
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

app.UseRateLimiter(); // must run before the endpoints

// The full handler: a bad token is a 401, never a 500.
app.MapPost("/auth/refresh", async (RefreshRequest request, TokenService tokens, CancellationToken ct) =>
{
    try
    {
        var (access, refresh) = await tokens.RefreshAsync(request.RefreshToken, ct);
        return Results.Ok(new { AccessToken = access, RefreshToken = refresh });
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Unauthorized();
    }
}).RequireRateLimiting("refresh");

public sealed record RefreshRequest(string RefreshToken);
```

A limiter with no partition key is one limiter for everyone — one bad client blocks every user, which is exactly what Level 4, note 06 warns against. A limiter with no `OnRejected` sends a 429 with no `Retry-After`, so a good client cannot back off cleanly. Both are fails.

## Acceptance criteria

- [ ] Refresh tokens are stored hashed in the database, never in plain text.
- [ ] Every refresh returns a new refresh token and revokes the old one.
- [ ] The old token stops working after one refresh.
- [ ] Presenting a revoked token revokes the whole family and returns 401.
- [ ] The revoke and the new token save happen in one transaction.
- [ ] The double-refresh case is handled and written down.
- [ ] No token appears in any log line.
- [ ] The refresh endpoint is rate limited.
- [ ] `dotnet build` succeeds.

## My review checklist

- [ ] Are tokens hashed? Plain text storage is a fail.
- [ ] Is rotation atomic? The old token revoke and the new token save must be one transaction.
- [ ] Is there reuse detection? Without it, rotation is only half the protection.
- [ ] Is the whole family revoked on reuse, not just one token?
- [ ] Is the refresh endpoint rate limited?
