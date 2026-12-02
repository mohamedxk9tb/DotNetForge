# 01 — JWT Auth

## TL;DR

I never trust the client. After login, my server signs a short-lived token, and it checks that token on every request. A token proves who the user is — it does not fix a bad secret or a bad password store.

## The problem I hit

My store API went live on a Friday. By Monday, someone was reading other users' orders. The bug was simple: the login endpoint returned a user id in plain text, and anyone could change the id from `5` to `6` and see another user's data. I had trusted the client. I never do that again.

## How it works

```mermaid
flowchart LR
    A[Login + password] --> B[Server checks hash]
    B --> C[Server signs JWT, 15 min]
    C --> D[Client sends Bearer token]
    D --> E[Server checks signature]
    E --> F[Request runs]
```

```csharp
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

public sealed class AuthService
{
    private readonly string _secret;
    private readonly string _issuer;
    private readonly string _audience;

    public AuthService(IConfiguration config)
    {
        // I fail fast with a clear message when the secret is missing
        // or too short, instead of crashing later with a null error.
        _secret = config["Jwt:Key"]!;
        if (string.IsNullOrWhiteSpace(_secret) || _secret.Length < 32)
        {
            throw new InvalidOperationException(
                "Jwt:Key is missing or too short (at least 32 characters).");
        }
        _issuer = config["Jwt:Issuer"] ?? "DotNetForge";
        // Issuer and audience are two different values: the issuer is
        // who made the token, the audience is who it is for.
        _audience = config["Jwt:Audience"] ?? "DotNetForge-Api";
    }

    public string CreateToken(string userId, string userName, string role)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(ClaimTypes.Name, userName),
            new Claim(ClaimTypes.Role, role),
        };

        var token = new JwtSecurityToken(
            issuer: _issuer,
            audience: _audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
```

I register validation in `Program.cs` with `AddJwtBearer`: `ValidateIssuer`, `ValidateAudience`, `ValidateLifetime`, and `ValidateIssuerSigningKey` all on, `ClockSkew` zero. `UseAuthentication` runs before `UseAuthorization`, and both run before my endpoints. A token lives 15 minutes: if it leaks, the damage ends in 15 minutes, not in 30 days. The secret comes from User Secrets or env vars, never from code — and the app throws `InvalidOperationException` at startup when it is missing or shorter than 32 characters. That fail-fast check already lives in the auth-store-api `Program.cs`.

💡 **Why this matters:** a JWT can be decoded by anyone, so I keep the claims small — id, name, role — and I never put secret data in a claim.

### Passwords: I hash, I never compare

I never store a plain-text password, not even for a demo. I hash each password from User Secrets in memory at startup, and I check a login with `VerifyHashedPassword` — never with `==`.

```csharp
using Microsoft.AspNetCore.Identity;

var hasher = new PasswordHasher<DemoUser>();

// At startup: hash the password from config, keep only the hash.
var hashed = hasher.HashPassword(new DemoUser("1", "admin", "", "Admin"), adminPassword);
var admin = new DemoUser("1", "admin", hashed, "Admin");

// At login: verify the typed password against the stored hash.
var result = hasher.VerifyHashedPassword(admin, admin.Password, request.Password);
if (result == PasswordVerificationResult.Failed) return Results.Unauthorized();
```

### Refresh tokens, and where I never store a token

A 15-minute token alone is annoying: the user must log in again every 15 minutes. The real fix is a refresh token: a long-lived, random value stored in my database, sent only to a `/refresh` endpoint, rotated on every use — each refresh gives a new access token and a new refresh token, and the old refresh token stops working. A stolen refresh token still hurts, so I also keep a revoke list for sensitive actions. I never store a token in `localStorage`: any script on the page can read it, so one XSS hole leaks every token. I keep tokens in memory, or in a `HttpOnly` cookie my JavaScript cannot read.

## What can go wrong

- A leaked secret: anyone can make a valid token for any user, including Admin. I change the secret at once and force everyone to log in again.
- A token in a log or a URL leaks. I never log a full token or put one in a URL.
- A weak secret: I use at least 32 random characters.
- A token with a stale role: if I remove an admin, their old token still says Admin until it expires. Short life limits this, and I add a revoke check for sensitive admin actions.

⚠️ **Watch out:** a `401` means no token, a bad token, or an expired token. A `403` means the token is valid, but the user has no permission. I never mix them up.

## When to use it

| Situation | My choice |
|---|---|
| API + mobile app, many servers | JWT — stateless, any server can check the signature |
| One server, easy revoke | Session with a cookie and server storage |
| Server-to-server calls | API key — it is not user login |
| A token that must die fast | Short life + refresh rotation + revoke check |

A session in server memory fails across three servers without shared storage — or sticky sessions, which break when that server restarts.

## Try it

1. I log in with curl, copy the token, and call `/me` with it, then with no token, then with a changed token.
2. I decode the token at jwt.io and check the `exp` claim. I never paste a real token into a public site.
3. I check that the secret, issuer, and audience match on both sides.

📌 **Remember:** the server proves who the user is on every request. The client is never trusted — not the id, not the role, not the token it made up itself.

## Exit checklist

- [ ] My secret comes from config, is at least 32 characters, and fails fast at startup.
- [ ] My token lives 15 minutes and carries only id, name, and role.
- [ ] Issuer and audience are two different values.
- [ ] My passwords are hashed, and my login never says if the user name exists.
- [ ] I have a refresh-token plan, and I never store a token in `localStorage`.

---

← Previous: [Pagination and Filtering](../../03-EF-Core-Data/notes/06-pagination-filtering.md) | [Next: Roles and Authorization →](02-roles-authorization.md) | [↑ Level contents](../README.md)
