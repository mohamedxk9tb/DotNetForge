# 07 — Refresh Token Reuse Detection

## TL;DR

a dead refresh token coming back means theft — I kill the whole token family.
Rotation alone is half the protection.

## The problem I hit

Rotation kills the old token on every refresh — but a thief who stole it can still try it. If my server only says "unknown token", the thief keeps the new token they made.

> ⚠️ **Watch out:** two tabs refreshing at once is not theft. One wins, the other looks like reuse.

## How it works

I add a reuse check to the flow from note 06, plus a short grace period for the double-refresh case. Revoke and new token save are one transaction. The clock comes from `TimeProvider`, not `DateTime.UtcNow`, so tests can freeze time.

```csharp
public sealed class TokenService(ShopDbContext db, IJwtService jwt, TimeProvider time, ILogger<TokenService> logger)
{
    public async Task<(string, string)> RefreshAsync(string presentedToken, CancellationToken ct)
        => await RefreshAsync(presentedToken, ct, allowRetry: true);

    private async Task<(string, string)> RefreshAsync(string presentedToken, CancellationToken ct, bool allowRetry)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var hash = NewTokenHash(presentedToken);
        var stored = await db.RefreshTokens.SingleOrDefaultAsync(t => t.TokenHash == hash, ct)
            ?? throw new UnauthorizedAccessException("Unknown refresh token.");

        // The three expiry checks, in full — the same checks as note 06.
        // A refresh with no expiry check is a refresh that never dies.
        if (stored.ExpiresAt <= now)
            throw new UnauthorizedAccessException("Refresh token has expired.");

        if (now >= stored.FamilyExpiresAt)
            throw new UnauthorizedAccessException("Refresh token family has expired. Sign in again.");

        if (stored.RevokedAt is not null)
        {
            // Grace period (10s). It covers only the sequential double-refresh:
            // two refreshes that arrive one after the other within 10 seconds,
            // like two tabs refreshing in turn. It does not cover two requests
            // that arrive at the same moment — those both read the token alive,
            // so the grace period never sees them. The RowVersion retry below
            // is what saves the simultaneous case.
            if (stored.RevokedAt.Value.AddSeconds(10) >= now
                && stored.ReplacedById is { } replacementId)
            {
                var replacement = await db.RefreshTokens.FindAsync([replacementId], ct);
                if (replacement is not null && replacement.RevokedAt is null)
                    return await RotateAsync(replacement, ct);
            }

            // Real reuse: the token was revoked more than 10 seconds ago and
            // it came back. I log the family Id — never the token — so the
            // exam question about "the logs for reuse events" has a log to read.
            logger.LogWarning("Refresh token reuse detected. FamilyId: {FamilyId}", stored.FamilyId);
            await RevokeFamilyAsync(stored.FamilyId, ct);
            throw new UnauthorizedAccessException("Refresh token reuse detected.");
        }

        try
        {
            return await RotateAsync(stored, ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Two refreshes arrived at the same moment and both read the token
            // alive. The first save bumped RowVersion, so my save failed.
            // I retry once: I reload the token, and the second run finds it
            // revoked inside the grace period, so it rotates the replacement
            // instead of killing the family. One retry only — if it fails
            // again, the exception stands and the user signs in again.
            if (!allowRetry)
                throw;
            db.ChangeTracker.Clear();
            return await RefreshAsync(presentedToken, ct, allowRetry: false);
        }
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

```mermaid
flowchart TD
    A[Token presented] --> B{Revoked already?}
    B -->|No| C[Rotate: revoke old, save new]
    B -->|Yes| D{Inside 10s grace + replacement live?}
    D -->|Yes| E[Rotate the replacement]
    D -->|No| F[Log family Id + revoke whole family]
    F --> G[401 reuse detected]
```

Read the diagram: a live token rotates at once, but a revoked token takes the decision path — inside the 10-second grace period with a live replacement I rotate the replacement, and past the grace period I log the family Id, revoke the whole family, and answer 401. The two branches to remember are the grace period and the family revoke.

- Grace period (10s): inside it, I rotate the replacement token once more, so the racing client still gets a working token.
- The retry above needs the `RowVersion` column from note 06 (`[Timestamp] public byte[] RowVersion`). Without it, two simultaneous refreshes both save and both live — two live tokens from one refresh.

> 💡 **Why this matters:** with it, the first reuse kills every token the thief made.

## What can go wrong

- **No grace period.** Two tabs at once look like theft.
- **Grace period alone, no concurrency check.** Two requests at the same moment both read the token alive and both rotate — two live tokens, and no grace period ever runs.
- **Revoke outside the transaction.** A crash leaves two live tokens.
- **Reuse with no log.** A user reports a logout and I have nothing to check. I log the family Id on every reuse.

## When to use it

| Situation | My call |
|---|---|
| Rotation, no reuse detection | Half the protection. |
| Two tabs, two devices | I need the grace period. |
| No rate limit on refresh | I add one — see note 09. |

## Try it

1. I log in, refresh to get token B, wait 11 seconds — past the 10-second grace period — then present token A. Token B must stop working too.
2. I send two refresh requests at once with the same token, and write down why a real user stays logged in: one save wins on `RowVersion`, the other retries once and rotates the replacement inside the grace period.

> 📌 **Remember:** I revoke the family, not the token. And I log the family Id, never the token.

## Exit checklist

- [ ] A revoked token presented again revokes the family, 401.
- [ ] Double-refresh is handled and written down.
- [ ] Revoke and save happen in one transaction.
- [ ] The grace period is 10 seconds; a later reuse still kills the family.
- [ ] Two simultaneous refreshes end with one live token, not two.
- [ ] A reuse writes a log line with the family Id.

---

← Previous: [Refresh Token Rotation](06-refresh-token-rotation.md) | [Next: Refresh Rate Limiting →](09-refresh-rate-limiting.md) | [↑ Appendix contents](../README.md)

Official docs: [Refresh token rotation — Microsoft Learn](https://learn.microsoft.com/en-us/entra/identity-platform/refresh-tokens)

Task: [task6.md](../tasks/task6.md)
