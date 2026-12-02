# 06 — Refresh Token Rotation

## TL;DR

every refresh gives the user a new refresh token and kills the old one.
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

    // Optimistic concurrency: two refreshes at the same moment both read
    // the live token. The first save bumps this version, the second save
    // fails with DbUpdateConcurrencyException instead of creating two live
    // tokens. The retry lives in note 07, where the race is handled.
    [Timestamp]
    public byte[] RowVersion { get; set; } = [];
}

// IJwtService is the seam: TokenService asks for an access token, and
// never knows how the token is signed. In the Level 4 shop I already have
// AuthService, so I can wrap it behind this interface instead of writing
// a second signer — the interface is what TokenService depends on.
public interface IJwtService
{
    string CreateAccessToken(Guid userId);
}

// One small signer: a 15-minute token, signed with Jwt:Key, clock from TimeProvider.
public sealed class JwtService(IConfiguration config, TimeProvider time) : IJwtService
{
    public string CreateAccessToken(Guid userId)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: config["Jwt:Issuer"] ?? "DotNetForge",
            audience: config["Jwt:Audience"] ?? "DotNetForge-Api",
            // I write "sub" itself, not ClaimTypes.NameIdentifier: this
            // constructor stores the claim name exactly as written, so the
            // long URI would stay long in the token and "sub" would read null.
            claims: [new Claim(JwtRegisteredClaimNames.Sub, userId.ToString())],
            expires: time.GetUtcNow().AddMinutes(15).UtcDateTime,
            signingCredentials: credentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

// In Program.cs:
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IJwtService, JwtService>();
builder.Services.AddScoped<TokenService>();

// In ShopDbContext — without this DbSet there is no RefreshTokens table:
public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

// Then the migration, so the table exists:

```bash
dotnet ef migrations add AddRefreshTokens
dotnet ef database update
```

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

    // Login: I create the first token of a new family, and I set
    // FamilyExpiresAt once, to now plus 30 days. Rotation only copies it.
    public async Task<(string Access, string Refresh)> LoginAsync(Guid userId, CancellationToken ct)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var rawRefresh = NewRawToken();
        db.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            TokenHash = NewTokenHash(rawRefresh),
            UserId = userId,
            FamilyId = Guid.NewGuid(), // a new family per login
            FamilyExpiresAt = now.AddDays(30),
            ExpiresAt = now.AddDays(7)
        });
        await db.SaveChangesAsync(ct);
        return (jwt.CreateAccessToken(userId), rawRefresh);
    }

    private static string NewRawToken()
        => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace("+", "-").Replace("/", "_").TrimEnd('=');

    private static string NewTokenHash(string rawToken)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));
}
```

![Refresh token rotation](../../assets/refresh-token-rotation.svg)

Read the diagram: the client sends only the old token — the server finds it by hash, checks the expiry and the 30-day family deadline, then revokes the old token and saves the new one in one transaction. The two numbers to hold on to are 15 minutes for the access token and 7 days for the refresh token.

The walkthrough, in short:

- `FamilyExpiresAt` is the absolute deadline of the whole family. I set it once at login, to the first issue time plus 30 days, and every rotation copies it unchanged. After that date I refuse any rotation, even if the current token has not expired yet, so a stolen family cannot stay alive forever by rotating.

The validation side: the access token from `IJwtService` is checked by the `AddJwtBearer` setup from Level 4, note 01 — `ClockSkew = TimeSpan.Zero` (the 5-minute default lets an expired token pass), `MapInboundClaims = false`, and `NameClaimType = "sub"` with `RoleClaimType = "role"`. With `MapInboundClaims = false`, claims arrive exactly as written in the token — nothing is renamed — and this repo's tokens carry the short `sub` and `role`, so I read `"sub"` and `"role"`. But the mapping alone is not enough: if the token itself carried the long name, no mapping setting would make `"sub"` appear. The token must carry the short name, and the validation must read the short name. The clock here also comes from `TimeProvider`, not `DateTime.UtcNow`.

> 💡 **Why this matters:** a stolen refresh token is useless after the real user refreshes once — but only if the real user refreshes first. If the thief refreshes first, the thief holds the new token and the real user's next refresh looks like reuse. That order — thief first — is exactly what note 07 exists for.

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

Task: [task6.md](../tasks/task6.md)
