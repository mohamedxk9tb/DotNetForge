# 01 — JWT Auth

## The real problem

A small store API went live on a Friday. By Monday, someone was reading other users' orders. The bug was simple. The login endpoint returned a user id in plain text. The client sent that id with every request. Anyone could change the id from `5` to `6` and see another user's data.

The team had no real login system. They trusted the client. That is the classic mistake. The client is never trusted. The server must prove who the user is on every request.

We need a login system that is simple, stateless, and safe. The server gives the user a token after login. The user sends that token with each request. The server checks the token and knows who the user is.

## Options

**Option A: Session with a cookie and server memory.** The server stores the session in memory or in a database. The browser sends a cookie. This is simple and easy to revoke. But it needs shared storage when you have many servers. It also needs more work for mobile apps.

**Option B: JWT (JSON Web Token).** The server signs a small token and gives it to the client. The client sends it in the `Authorization` header. The server checks the signature. No database lookup is needed for every request. This works well for APIs and mobile apps. The hard part is revoke: a valid token stays valid until it expires.

**Option C: API key only.** The client sends a fixed key. This is fine for server-to-server calls. It is bad for real users. A key does not say who the user is, and it is hard to change per user.

## Trade-offs

Sessions are easy to revoke, but they need shared state. JWT is stateless and fast, but revoke is hard. API keys are simple, but they are not user login.

JWT also has a size cost. A token is sent on every request. Keep it small: user id, name, and role.

## My decision and why

Use JWT for this level. Use a short life: 15 minutes. Use a long random secret from config, never from code. Use HTTPS only. Send the token as a Bearer token in the header.

Why short life? If a token leaks, the damage ends in 15 minutes, not in 30 days. In a real app, add refresh tokens later.

Why from config? A secret in code will leak on GitHub. A secret in config can change per environment. This is a rule, not a choice.

## Code

```csharp
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

public sealed class AuthService
{
    private readonly string _secret;
    private readonly string _issuer;

    public AuthService(IConfiguration config)
    {
        // Read the secret from config. Never hard-code it.
        _secret = config["Jwt:Key"]
            ?? throw new InvalidOperationException("Jwt:Key is missing.");
        _issuer = config["Jwt:Issuer"] ?? "DotNetForge";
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
            audience: _issuer,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
```

Register it in `Program.cs`:

```csharp
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Issuer"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)),
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();
app.UseAuthentication();
app.UseAuthorization();
```

## How I hash passwords

I never store a plain-text password, not even for a demo. I read the demo users from User Secrets at startup, I hash each password in memory with `PasswordHasher`, and I check a login with `VerifyHashedPassword`. I never compare a password with `==`.

```csharp
using Microsoft.AspNetCore.Identity;

var hasher = new PasswordHasher<DemoUser>();

// At startup: hash the password from config, keep only the hash in memory.
var adminPassword = builder.Configuration["DemoUsers:Admin:Password"]!;
var hashed = hasher.HashPassword(new DemoUser("1", "admin", "", "Admin"), adminPassword);
var admin = new DemoUser("1", "admin", hashed, "Admin");

// At login: verify the typed password against the stored hash.
var result = hasher.VerifyHashedPassword(admin, admin.Password, request.Password);
if (result == PasswordVerificationResult.Failed) return Results.Unauthorized();
```

I set the demo users with User Secrets:

```bash
dotnet user-secrets set "DemoUsers:Admin:UserName" "admin"
dotnet user-secrets set "DemoUsers:Admin:Password" "<a-demo-password>"
dotnet user-secrets set "DemoUsers:Sara:UserName" "sara"
dotnet user-secrets set "DemoUsers:Sara:Password" "<another-demo-password>"
```

The app throws at startup if a demo user is missing, so a forgotten secret fails fast instead of silently logging nobody in.

## Line-by-line walkthrough

`_secret` comes from `IConfiguration`: User Secrets, env vars, or `appsettings.json`. The `?? throw` line fails fast if it is missing.

`CreateToken` builds a signing key from the secret bytes. `HmacSha256` is a strong, common signing algorithm. Do not use `none`. Never accept an unsigned token.

The claims are the facts inside the token: id, name, and role. Keep this list small. Do not put secret data in a claim. A JWT can be decoded by anyone.

`expires: DateTime.UtcNow.AddMinutes(15)` sets the short life. Always use `UtcNow`, not local time. Servers in different time zones must agree.

`AddJwtBearer` tells ASP.NET Core how to check the token. `ValidateLifetime` rejects expired tokens. `ValidateIssuerSigningKey` rejects tokens signed with a wrong secret. `ClockSkew = TimeSpan.Zero` removes the default 5-minute grace time.

`UseAuthentication` must come before `UseAuthorization`, and both must come before your endpoints. Order matters.

## What can go wrong in production

A leaked secret is the worst case. If the secret leaks, anyone can make a valid token for any user, including Admin. Change the secret at once, and force all users to log in again.

A long token life makes a leak worse. A token in a log file is also a leak. Never log a full token. Never put a token in a URL. URLs stay in browser history and server logs.

A weak secret is easy to guess. Use at least 32 random characters.

## How to debug it

First, check the response. A `401` means no token, a bad token, or an expired token. A `403` means the token is valid, but the user has no permission. Do not mix them up.

Test login with curl. Send the token as `Authorization: Bearer <token>`. Decode it at jwt.io to see the claims and expiry. Do not paste a real token into a public site.

Check the secret on both sides. The login code and the validation code must use the same secret, issuer, and audience.

## How I review this in a PR

I would ask: where is the secret? Is it in code? Is it short? Is the token life short? Are passwords hashed, not stored in plain text? Is the login endpoint rate-limited? Is HTTPS forced?

I would reject a PR that logs tokens or puts secrets in committed config.

## Common mistakes

- Putting the JWT secret in code or in a committed config file.
- Using a long token life, such as 30 days, with no refresh token plan.
- Trusting the role from the client. The role must come from the server, inside the signed token.
- Forgetting `UseAuthentication()` or putting it after the endpoints.
- Returning a detailed error that tells an attacker if the user name exists. Say only "Invalid login."
- Not hashing passwords. A JWT does not fix a plain-text password store.

A token proves who you are. It does not fix a bad secret or a bad password store.

---

← Previous: [Pagination and Filtering](../../03-EF-Core-Data/notes/06-pagination-filtering.md) | [Next: Roles and Authorization →](02-roles-authorization.md) | [↑ Level contents](../README.md)
