# 06 — Refresh Token Rotation

**TL;DR:** every refresh gives the user a new refresh token and kills the old one.
A refresh token is single-use. I store only its hash, never the raw value.

## The problem I hit

An access token lives for 15 minutes. A refresh token lives for days, so the user does not log in every 15 minutes. But a refresh token that never changes is a master key. If it is stolen, the thief can make new access tokens forever. I need long sessions that are safe to lose.

> ⚠️ **Watch out:** a refresh token in a log, a URL, or an error message is a leak. I never log tokens, even partly. I log the family Id, never the token.

## How it works

I keep a `RefreshToken` table: the token hash, the user Id, the family Id, the expiry dates, and the Id of the token that replaced it. Rotation is one database transaction: I revoke the old token and save the new one together.

```csharp
public sealed class RefreshToken
{
    public Guid Id { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public Guid FamilyId { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime FamilyExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public Guid? ReplacedById { get; set; }
}

public sealed class TokenService(ShopDbContext db, IJwtService jwt, TimeProvider time)
{
    public async Task<(string Access, string Refresh)> RefreshAsync(string presentedToken, CancellationToken ct)
    {
        var hash = NewTokenHash(presentedToken);
        var stored = await db.RefreshTokens.SingleOrDefaultAsync(t => t.TokenHash == hash, ct)
            ?? throw new UnauthorizedAccessException("Unknown refresh token.");

        if (stored.ExpiresAt <= time.GetUtcNow().UtcDateTime)
            throw new UnauthorizedAccessException("Refresh token has expired.");

        if (time.GetUtcNow().UtcDateTime >= stored.FamilyExpiresAt)
            throw new UnauthorizedAccessException("Refresh token family has expired. Sign in again.");

        if (stored.RevokedAt is not null)
            throw new UnauthorizedAccessException("Refresh token was already used.");

        var rawNext = NewRawToken();
        var next = new RefreshToken
        {
            Id = Guid.NewGuid(),
            TokenHash = NewTokenHash(rawNext),
            UserId = stored.UserId,
            FamilyId = stored.FamilyId,
            FamilyExpiresAt = stored.FamilyExpiresAt,
            ExpiresAt = time.GetUtcNow().AddDays(7).UtcDateTime
        };

        stored.RevokedAt = time.GetUtcNow().UtcDateTime;
        stored.ReplacedById = next.Id;
        db.RefreshTokens.Add(next);
        await db.SaveChangesAsync(ct);

        return (jwt.CreateAccessToken(stored.UserId), rawNext);
    }

    private static string NewRawToken()
        => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace("+", "-").Replace("/", "_").TrimEnd('=');

    private static string NewTokenHash(string rawToken)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));
}
```

The walkthrough, in short:

- `FamilyExpiresAt` is the absolute deadline of the whole family. I set it once at login, to the first issue time plus 30 days, and every rotation copies it unchanged. After that date I refuse any rotation, even if the current token has not expired yet, so a stolen family cannot stay alive forever by rotating.

The validation side: the access token from `IJwtService` is checked by the `AddJwtBearer` setup from Level 4, note 01 — `ClockSkew = TimeSpan.Zero` (the 5-minute default lets an expired token pass), `MapInboundClaims = false` (else `sub` is renamed and `User.FindFirst("sub")` returns null) — and the clock here also comes from `TimeProvider`, not `DateTime.UtcNow`.

> 💡 **Why this matters:** a stolen refresh token is useless after the real user refreshes once — the old token is dead, and the thief cannot make new access tokens from it.

## What can go wrong

- **Refresh token in a log.** A log line with the token is a leak. I never log tokens, even partly.

## When to use it

| Situation | My call |
|---|---|
| A demo with no real users | I skip rotation. A long-lived token is fine. |
| A shop, a bank, anything with money or private data | Rotation with reuse detection (this note + the next one). |
| Two refresh requests at the same time | I handle it with a short grace period or a retry — see the next note. |

## Try it

1. I add the `RefreshToken` table with the fields above.
2. I add a login endpoint that creates an access token (15 minutes) and a refresh token (7 days), and stores only the hash.
3. I refresh once and check that the old token no longer works and the new one does.
4. I check my logs: no token, full or partial, appears in any log line.

> 📌 **Remember:** the client stores only the newest token. An old token left in storage causes false reuse alarms — and reuse alarms kill the whole family.

## Exit checklist

- [ ] Refresh tokens are stored hashed, never in plain text.
- [ ] Every refresh returns a new refresh token and revokes the old one.
- [ ] The family has one absolute deadline that rotation never extends.
- [ ] No token appears in any log line.

---

← Previous: [Integration Testing with Testcontainers](05-integration-testing-testcontainers.md) | [Next: Reuse Detection →](07-refresh-token-reuse-detection.md) | [↑ Appendix contents](../README.md)

Official docs: [Refresh tokens — Microsoft Learn](https://learn.microsoft.com/en-us/entra/identity-platform/refresh-tokens)
