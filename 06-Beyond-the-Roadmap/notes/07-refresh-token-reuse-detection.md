# 07 — Refresh Token Reuse Detection

**TL;DR:** if a dead refresh token ever comes back, I assume theft and kill the whole token family.
Rotation alone is only half the protection. Reuse detection is the other half.

## The problem I hit

Rotation kills the old token on every refresh. But a thief who stole the old token can still try it. If my server only says "unknown token", the thief keeps the new token they made from the stolen one.

The rule is simple: a refresh token is single-use. If a dead token ever comes back, something is wrong, and the whole family dies.

> ⚠️ **Watch out:** two tabs refreshing at the same time is not theft. One wins, the other looks like reuse. If I kill the family on every double refresh, I log real users out for no reason.

## How it works

I add a reuse check to the refresh flow from note 06, plus a short grace period for the double-refresh case. The revoke and the new token save must be one database transaction.

```csharp
public sealed class TokenService(ShopDbContext db, IJwtService jwt)
{
    public async Task<(string Access, string Refresh)> RefreshAsync(string presentedToken, CancellationToken ct)
    {
        var hash = NewTokenHash(presentedToken);
        var stored = await db.RefreshTokens.SingleOrDefaultAsync(t => t.TokenHash == hash, ct)
            ?? throw new UnauthorizedAccessException("Unknown refresh token.");

        if (stored.ExpiresAt <= DateTime.UtcNow)
            throw new UnauthorizedAccessException("Refresh token has expired.");
        if (DateTime.UtcNow >= stored.FamilyExpiresAt)
            throw new UnauthorizedAccessException("Refresh token family has expired. Sign in again.");

        if (stored.RevokedAt is not null)
        {
            // Grace period (10s): two tabs racing, not theft. I rotate the
            // replacement token once more instead of killing the family.
            if (stored.RevokedAt.Value.AddSeconds(10) >= DateTime.UtcNow
                && stored.ReplacedById is { } replacementId)
            {
                var replacement = await db.RefreshTokens.FindAsync([replacementId], ct);
                if (replacement is not null && replacement.RevokedAt is null)
                    return await RotateAsync(replacement, ct);
            }

            // Real reuse after the grace period: possible theft. I kill the family.
            await RevokeFamilyAsync(stored.FamilyId, ct);
            throw new UnauthorizedAccessException("Refresh token reuse detected.");
        }

        // Normal rotation: revoke the presented token, save a new one, return both.
        return await RotateAsync(stored, ct);
    }

    private async Task<(string Access, string Refresh)> RotateAsync(RefreshToken oldToken, CancellationToken ct)
    {
        var rawNext = NewRawToken();
        var next = new RefreshToken
        {
            Id = Guid.NewGuid(),
            TokenHash = NewTokenHash(rawNext),
            UserId = oldToken.UserId,
            FamilyId = oldToken.FamilyId,
            FamilyExpiresAt = oldToken.FamilyExpiresAt,
            ExpiresAt = DateTime.UtcNow.AddDays(7)
        };

        oldToken.RevokedAt = DateTime.UtcNow;
        oldToken.ReplacedById = next.Id;
        db.RefreshTokens.Add(next);
        await db.SaveChangesAsync(ct);

        return (jwt.CreateAccessToken(oldToken.UserId), rawNext);
    }

    // Revokes every live token of one family, in one save.
    private async Task RevokeFamilyAsync(Guid familyId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var tokens = await db.RefreshTokens
            .Where(t => t.FamilyId == familyId && t.RevokedAt is null)
            .ToListAsync(ct);
        foreach (var token in tokens)
        {
            token.RevokedAt = now;
        }
        await db.SaveChangesAsync(ct);
    }
}
```

The walkthrough, in short:

- The grace period (10 seconds) covers two tabs refreshing at the same time. Inside it, I rotate the replacement token once more and return the fresh pair, so the racing client still gets a working token.
- The refresh endpoint is rate limited, because it is a favorite target for attackers. I use the rate limiter from Level 4, note 06 (`04-Backend-Skills/notes/06-rate-limiting.md`):

```csharp
builder.Services.AddRateLimiter(options =>
    options.AddFixedWindowLimiter("refresh", o =>
    {
        o.Window = TimeSpan.FromMinutes(1);
        o.PermitLimit = 5; // 5 refresh tries per minute per client is plenty
    }));

app.MapPost("/auth/refresh", ...).RequireRateLimiting("refresh");
```

> 💡 **Why this matters:** without reuse detection, a thief who steals a refresh token keeps a live session until the family expires. With it, the first reuse kills every token the thief made.

## What can go wrong

- **No rate limit on refresh.** An attacker can brute-force refresh tokens forever. I rate limit the endpoint.

## When to use it

| Situation | My call |
|---|---|
| Rotation without reuse detection | Half the protection. I add this note. |
| A demo with no real users | I skip both. |
| Two tabs, two devices, one account | I need the grace period, or real users get logged out. |
| A refresh endpoint with no rate limit | I add one before I ship. |

## Try it

1. I log in, refresh to get token B, then present token A again. The whole family must be revoked, and token B must stop working too.
2. I send two refresh requests at the same time with the same token. I write down what my code does, and why a real user must not be logged out by this.
3. I check that the refresh endpoint is rate limited, and that no token appears in any log line.

> 📌 **Remember:** I revoke the family, not the token. And I log the family Id, never the token.

## Exit checklist

- [ ] Presenting a revoked token revokes the whole family and returns 401.
- [ ] The double-refresh case is handled (grace period) and written down.
- [ ] The revoke and the new token save happen in one transaction.
- [ ] The refresh endpoint is rate limited, and no token appears in any log.

---

← Previous: [Refresh Token Rotation](06-refresh-token-rotation.md) | [Next: Resources — books and courses →](../../resources.md) | [↑ Appendix contents](../README.md)

Official docs: [Refresh token rotation — Microsoft Learn](https://learn.microsoft.com/en-us/entra/identity-platform/refresh-tokens)
