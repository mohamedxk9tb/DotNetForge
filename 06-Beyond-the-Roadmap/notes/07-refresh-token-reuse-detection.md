# 07 — Refresh Token Reuse Detection

**TL;DR:** a dead refresh token coming back means theft — I kill the whole token family.
Rotation alone is half the protection.

## The problem I hit

Rotation kills the old token on every refresh — but a thief who stole it can still try it. If my server only says "unknown token", the thief keeps the new token they made.

> ⚠️ **Watch out:** two tabs refreshing at once is not theft. One wins, the other looks like reuse.

## How it works

I add a reuse check to the flow from note 06, plus a short grace period for the double-refresh case. Revoke and new token save are one transaction. The clock comes from `TimeProvider`, not `DateTime.UtcNow`, so tests can freeze time.

```csharp
public sealed class TokenService(ShopDbContext db, IJwtService jwt, TimeProvider time)
{
    public async Task<(string, string)> RefreshAsync(string presentedToken, CancellationToken ct)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var hash = NewTokenHash(presentedToken);
        var stored = await db.RefreshTokens.SingleOrDefaultAsync(t => t.TokenHash == hash, ct)
            ?? throw new UnauthorizedAccessException("Unknown refresh token.");

        // Expiry checks from note 06 go here.

        if (stored.RevokedAt is not null)
        {
            // Grace period (10s).
            if (stored.RevokedAt.Value.AddSeconds(10) >= now
                && stored.ReplacedById is { } replacementId)
            {
                var replacement = await db.RefreshTokens.FindAsync([replacementId], ct);
                if (replacement is not null && replacement.RevokedAt is null)
                    return await RotateAsync(replacement, ct);
            }

            await RevokeFamilyAsync(stored.FamilyId, ct);
            throw new UnauthorizedAccessException("Refresh token reuse detected.");
        }

        return await RotateAsync(stored, ct);
    }

    private async Task<(string, string)> RotateAsync(RefreshToken oldToken, CancellationToken ct)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var rawNext = NewRawToken();
        var next = new RefreshToken
        {
            Id = Guid.NewGuid(),
            TokenHash = NewTokenHash(rawNext),
            UserId = oldToken.UserId,
            FamilyId = oldToken.FamilyId,
            FamilyExpiresAt = oldToken.FamilyExpiresAt,
            ExpiresAt = now.AddDays(7)
        };

        oldToken.RevokedAt = now;
        oldToken.ReplacedById = next.Id;
        db.RefreshTokens.Add(next);
        await db.SaveChangesAsync(ct);

        return (jwt.CreateAccessToken(oldToken.UserId), rawNext);
    }

    private async Task RevokeFamilyAsync(Guid familyId, CancellationToken ct)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var tokens = await db.RefreshTokens
            .Where(t => t.FamilyId == familyId && t.RevokedAt is null)
            .ToListAsync(ct);
        foreach (var token in tokens) token.RevokedAt = now;
        await db.SaveChangesAsync(ct);
    }
}
```

- Grace period (10s): inside it, I rotate the replacement token once more, so the racing client still gets a working token.

> 💡 **Why this matters:** with it, the first reuse kills every token the thief made.

## What can go wrong

- **No grace period.** Two tabs at once look like theft.
- **Revoke outside the transaction.** A crash leaves two live tokens.

## When to use it

| Situation | My call |
|---|---|
| Rotation, no reuse detection | Half the protection. |
| Two tabs, two devices | I need the grace period. |
| No rate limit on refresh | I add one — see note 09. |

## Try it

1. I log in, refresh to get token B, then present token A. Token B must stop working too.
2. I send two refresh requests at once with the same token, and write down why a real user stays logged in.

> 📌 **Remember:** I revoke the family, not the token. And I log the family Id, never the token.

## Exit checklist

- [ ] A revoked token presented again revokes the family, 401.
- [ ] Double-refresh is handled and written down.
- [ ] Revoke and save happen in one transaction.
- [ ] The grace period is 10 seconds; a later reuse still kills the family.

---

← Previous: [Refresh Token Rotation](06-refresh-token-rotation.md) | [Next: Refresh Rate Limiting →](09-refresh-rate-limiting.md) | [↑ Appendix contents](../README.md)

Official docs: [Refresh token rotation — Microsoft Learn](https://learn.microsoft.com/en-us/entra/identity-platform/refresh-tokens)
