# JWT — Cheat Sheet

A JSON Web Token proves who the caller is. It is not magic. It is three parts, joined by dots.

## The Three Parts

```text
eyJhbGciOiJIUzI1NiIs... . eyJzdWIiOiIxMjMiLC... . SflKxwRJSMeKKF2QT4fwpMeJf36POk6yJV_adQssw5c
|_______ header _______| |________ payload _______| |______ signature _______|
```

| Part | What is inside | Secret? |
|---|---|---|
| Header | Algorithm (`HS256`) and token type (`JWT`) | No |
| Payload | Claims: who (`sub`), role, when it ends (`exp`) | No — anyone can read it |
| Signature | Hash of header + payload + your secret key | Yes — this is the trust |

Anyone can decode the payload. **Never put a password, a secret, or private data in a token.**

## The Flow

1. User sends email + password to `/login`.
2. Server checks the password hash.
3. Server makes a token: `header.payload.signature`, with `exp` in 15 minutes.
4. Client sends the token on every request: `Authorization: Bearer <token>`.
5. Server checks the signature with its secret key. Good signature = trusted claims.

See `assets/jwt-flow.svg` for the picture.

## The Claims You Need

| Claim | Meaning |
|---|---|
| `sub` | Who this is (user ID) |
| `name` / `email` | Display info, not trust |
| `role` | What they can do (`Admin`, `Customer`) |
| `iat` | When the token was made |
| `exp` | When the token dies (must be short) |

## Lifetime Rules

| Rule | Why |
|---|---|
| Access token lives 15 minutes | A stolen token dies fast |
| Use refresh tokens for long sessions | The access token stays short |
| Check `exp` on every request | An expired token is a dead token |
| Never make a token that never expires | That is a password with extra steps |

## Where To Store It

| Place | Safe? |
|---|---|
| `httpOnly` cookie | Best for browsers — JavaScript cannot read it |
| Memory (SPA variable) | OK — lost on refresh, but safe from XSS theft |
| `localStorage` | Bad — any script on the page can steal it |
| In the URL | Never — URLs end up in logs |

## The 7 Mistakes

1. **Long secret?** No — use a long random secret, at least 32 characters.
2. **Secret in code?** Never. User Secrets in dev, environment variables in production.
3. **Password in the token?** Never. Tokens are readable by anyone.
4. **Token never expires?** Never. 15 minutes is a good start.
5. **Trust the `role` claim blindly?** Check it against your rules on every request.
6. **Same secret for dev and production?** Never. Different secret per place.
7. **No HTTPS?** Then the token travels in plain text. Always HTTPS in production.

## Quick Check (C#)

```csharp
// Make a token (login)
var token = new JwtSecurityToken(
    claims: [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
             new Claim(ClaimTypes.Role, "Customer")],
    expires: DateTime.UtcNow.AddMinutes(15),
    signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

// Read a token (middleware does this for you)
app.UseAuthentication();
app.UseAuthorization();
```

Order matters: `UseAuthentication()` first, then `UseAuthorization()`.
