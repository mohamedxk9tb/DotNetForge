# 06 — Refresh Token Rotation

Refresh token rotation gives the user a new refresh token on every use, and kills the old one.

## The real problem

An access token lives for 15 minutes. A refresh token lives for days, so the user does not log in every 15 minutes. But a refresh token that never changes is a master key. If it is stolen, the thief can make new access tokens forever, until it expires or the user changes their password. You need long sessions that are safe to lose: a stolen token must stop working the moment the real user uses their own token again.

## Options

**Option A: Long-lived refresh token, no rotation.** Simple, but a stolen token works until it expires. You cannot tell a stolen token from a real one.

**Option B: Rotation.** Every refresh returns a new refresh token and deletes the old one. The old token can be used only once. If it is used twice, something is wrong.

**Option C: Rotation with reuse detection.** Like B, but if an old token is ever used again, the server deletes the whole token family. A thief who tries an old token loses everything. This is the safest option.

## Trade-offs

Use rotation with reuse detection for any app where accounts matter: shops, banks, anything with money or private data. Do not use it for a demo with no real users. It needs a database table, a token family, and careful code. A bug here locks real users out.

Rotation costs a database write on every refresh, and it needs the client to store the newest token. If two requests refresh at the same time with the same token, one of them looks like reuse. You need a short grace period or a retry, or users get logged out for no reason.

## The senior decision and why

A senior picks Option C for real products. The rule is simple: a refresh token is single-use. Use it once, get a new one, and the old one is dead. If a dead token ever comes back, assume theft and kill the whole family. A senior also keeps access tokens short, stores refresh tokens hashed in the database, and never puts a refresh token in a URL or a log. And the refresh endpoint is rate limited, because it is a favorite target for attackers.

## Code

```csharp
public sealed class RefreshToken
{
    public Guid Id { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public Guid FamilyId { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public Guid? ReplacedById { get; set; }
}

public sealed class TokenService(ShopDbContext db, IJwtService jwt)
{
    public async Task<(string Access, string Refresh)> RefreshAsync(string presentedToken, CancellationToken ct)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(presentedToken));
        var stored = await db.RefreshTokens.SingleOrDefaultAsync(t => t.TokenHash == Convert.ToHexString(hash), ct)
            ?? throw new UnauthorizedAccessException("Unknown refresh token.");

        if (stored.RevokedAt is not null)
        {
            // Reuse of a dead token: possible theft. Kill the whole family.
            await RevokeFamilyAsync(stored.FamilyId, ct);
            throw new UnauthorizedAccessException("Refresh token reuse detected.");
        }

        stored.RevokedAt = DateTime.UtcNow;
        var next = new RefreshToken
        {
            TokenHash = NewTokenHash(), UserId = stored.UserId,
            FamilyId = stored.FamilyId, ExpiresAt = DateTime.UtcNow.AddDays(7)
        };
        stored.ReplacedById = next.Id;
        db.RefreshTokens.Add(next);
        await db.SaveChangesAsync(ct);
        return (jwt.CreateAccessToken(stored.UserId), next.TokenHash);
    }
}
```

## Line-by-line walkthrough

- `TokenHash` stores a hash, not the token itself. A database leak does not give away live tokens.
- `FamilyId` groups all tokens from one login. Killing the family logs out every device from that login.
- `RevokedAt` marks a used token as dead. `ReplacedById` points to the new token, so you can trace the chain.
- If a revoked token is presented again, it is reuse. The code revokes the whole family and refuses.
- The old token is revoked and the new token is saved in the same `SaveChangesAsync`. Half-done rotation is worse than none.

## What can go wrong in production

- **Double refresh.** Two requests refresh at the same time. One wins, the other looks like reuse, and the user is logged out. Add a short grace period or make the client refresh once.
- **Tokens stored in plain text.** A database leak hands attackers live sessions. Always store hashes.
- **No family revoke.** You revoke one token, but the thief already rotated it into a new one. Revoke the family, not just the token.
- **Refresh token in a log.** A log line with the token is a leak. Never log tokens, even partly.
- **No expiry.** A refresh token that never expires is a forever key. Seven days is a common limit, with a longer absolute limit per family.

## How to debug it

If a user is logged out for no reason, check the token chain: find their family, and look at `RevokedAt` and `ReplacedById`. A double refresh shows two refreshes at the same second. If refresh always fails, check the hash: is the client sending the raw token, and is the server hashing it the same way? If reuse detection fires for everyone, the client is probably retrying the same token, or two tabs are refreshing at once. Log the family Id, never the token.

## How a senior would review this in a PR

- Are tokens hashed in the database? Plain text storage is a fail.
- Is rotation atomic? The old token revoke and the new token save must be one transaction.
- Is there reuse detection? Without it, rotation is only half the protection.
- Is the whole family revoked on reuse? Revoking one token leaves the thief's new token alive.
- Is the refresh endpoint rate limited? It is a brute-force target.
- Does the client store only the newest token? An old token in storage causes false reuse alarms.

## Common mistakes

1. **Storing tokens in plain text.** Hash them, like passwords.
2. **No reuse detection.** Rotation without it does not catch a stolen token.
3. **Revoking one token, not the family.** The thief keeps the new token they made.
4. **Logging the token.** Tokens never appear in logs, URLs, or error messages.
5. **No handling for double refresh.** Two tabs refreshing at once must not log the user out.

---

← Previous: [Integration Testing with Testcontainers](05-integration-testing-testcontainers.md) | [Next: Resources — books and courses →](../../resources.md) | [↑ Appendix contents](../README.md)
