# 01 — JWT Auth

## TL;DR

I never trust the client. After login, my server signs a short-lived token and checks it on every request. A token proves who the user is — nothing more.

## The problem I hit

My store API went live on a Friday. By Monday, someone was reading other users' orders: the login endpoint returned a user id in plain text, and anyone could change `5` to `6` and see another user's data. I had trusted the client. I never do that again.

## How it works

My service reads time from a `TimeProvider` — a clock I can freeze in tests — instead of `DateTime.UtcNow`.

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
    // TimeProvider is a clock I can freeze in tests (note 07).
    private readonly TimeProvider _time;

    public AuthService(IConfiguration config, TimeProvider time)
    {
        _secret = config["Jwt:Key"]!;
        if (string.IsNullOrWhiteSpace(_secret) || _secret.Length < 32)
        {
            throw new InvalidOperationException(
                "Jwt:Key is missing or too short.");
        }
        _issuer = config["Jwt:Issuer"] ?? "DotNetForge";
        _audience = config["Jwt:Audience"] ?? "DotNetForge-Api";
        _time = time;
    }

    public string CreateToken(string userId, string userName, string role)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId),
            new Claim("name", userName),
            new Claim("role", role),
        };

        var token = new JwtSecurityToken(
            issuer: _issuer,
            audience: _audience,
            claims: claims,
            expires: _time.GetUtcNow().AddMinutes(15).UtcDateTime,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
```

I register validation in `Program.cs` with `AddJwtBearer`: `ValidateIssuer`, `ValidateAudience`, `ValidateLifetime`, and `ValidateIssuerSigningKey` all on. I also set `NameClaimType = "sub"` and `RoleClaimType = "role"`, so the framework reads the user id and the role from the same short names my token carries. `UseAuthentication` runs before `UseAuthorization`, both before my endpoints. A token lives 15 minutes, so a leak hurts for 15 minutes — after note 07's ClockSkew fix. With the default 5-minute skew, a leaked token still passes for 20 minutes. The secret comes from User Secrets or env vars, never from code — the app throws at startup when it is missing or short. Three settings trap beginners — `ClockSkew`, `MapInboundClaims`, and the clock — see note 07.

> 💡 **Why this matters:** a JWT can be decoded by anyone, so I keep the claims small — id, name, role — never secret data.

![JWT flow](../../assets/jwt-flow.svg)

Read the diagram: the five steps match the flow above — I log in, the server checks the hash, signs a token, and I send it as a Bearer token on every request while the server checks the signature.

![JWT flow, animated](../../assets/animated/jwt-flow.svg)

### Passwords

I never store a plain-text password, not even for a demo. I hash it in memory at startup and check a login with `VerifyHashedPassword` — never with `==`.

```csharp
using Microsoft.AspNetCore.Identity;

// DemoUser is a small record: id, name, hashed password, role.
public sealed record DemoUser(string Id, string UserName, string Password, string Role);

// adminPassword comes from User Secrets, never from code:
//   dotnet user-secrets set "DemoUsers:Admin:Password" "admin123"
var adminPassword = builder.Configuration["DemoUsers:Admin:Password"]!;

var hasher = new PasswordHasher<DemoUser>();

// At startup: hash it, keep only the hash.
var hashed = hasher.HashPassword(new DemoUser("1", "admin", "", "Admin"), adminPassword);
var admin = new DemoUser("1", "admin", hashed, "Admin");

// At login: verify the typed password.
var result = hasher.VerifyHashedPassword(admin, admin.Password, request.Password);
if (result == PasswordVerificationResult.Failed) return Results.Json(new { Error = "Invalid login." }, statusCode: 401);
```

### Refresh tokens

A 15-minute token alone means a login every 15 minutes. The fix is a refresh token: a long-lived, random value in my database, sent only to `/refresh` and rotated on every use. The full design is in appendix notes 06, 07, and 09. I never store a token in `localStorage`: any script on the page can read it. I keep tokens in memory, or in a `HttpOnly` cookie (JavaScript cannot read the cookie).

## What can go wrong

- A leaked secret lets anyone make a valid token for any user, including Admin. I change it at once and force everyone to log in again.
- I never log a full token or put one in a URL — both leak.
- A weak secret: at least 32 random characters.
- A token with a stale role: if I remove an admin, their old token still says Admin until it expires. Short life limits it.

> ⚠️ **Watch out:** a `401` means no token, a bad token, or an expired token; a `403` means the token is valid but the user has no permission. I never mix them up.

## When to use it

| Situation | My choice |
|---|---|
| API + mobile app, many servers | JWT — stateless, any server checks the signature |
| One server, easy revoke | Session in a cookie with server storage |
| Server-to-server calls | API key — it is not user login |
| A token that must die fast | Short life + refresh rotation + revoke check |

## Try it

1. I log in with curl and call `/me`: with the token, with no token, with a changed token.
2. I decode the token payload locally and check the `exp` claim — I split the token on `.`, take the middle part, and base64-decode it. I never paste a real token on a public site like jwt.io.

```bash
# Decode the payload locally: split on ".", decode the middle part.
python3 -c "import sys, base64, json; p = sys.argv[1].split('.')[1]; print(json.loads(base64.urlsafe_b64decode(p + '=' * (-len(p) % 4))))" "$TOKEN"
```
3. I check secret, issuer, and audience match.

> 📌 **Remember:** the server proves who the user is on every request. The client is never trusted — not the id, not the role, not its own token.

## Exit checklist

- [ ] My secret comes from config, is 32+ characters, and fails fast.
- [ ] My token lives 15 minutes and carries only id, name, role.
- [ ] Issuer and audience are different values.
- [ ] Passwords are hashed, and login never says if the user name exists.
- [ ] I have a refresh-token plan, and I never store a token in `localStorage`.

---

← Previous: [Pagination and Filtering](../../03-EF-Core-Data/notes/06-pagination-filtering.md) | [Next: JWT Traps →](07-jwt-traps.md) | [↑ Level contents](../README.md)

Task: [task1.md](../tasks/task1.md) | Example: [01-jwt-auth.cs](../examples/01-jwt-auth.cs)
