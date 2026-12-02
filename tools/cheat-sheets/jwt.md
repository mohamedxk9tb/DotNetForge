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

![JWT flow](../../assets/jwt-flow.svg)

Read the diagram: the five steps above — login, hash check, sign, Bearer on every request, signature check — are the same five boxes in the picture.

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
| Access token lives 15 minutes (20 with the default 5-minute ClockSkew — set it to zero, note 07) | A stolen token dies fast |
| Use refresh tokens for long sessions | The access token stays short |
| Check `exp` on every request | With ClockSkew zero, an expired token is dead at once — with the default skew it still passes for 5 more minutes |
| Never make a token that never expires | That is a password with extra steps |
| Set `ClockSkew` to zero | The 5-minute default lets an expired token pass for 5 more minutes |

Scope note: "no database check per request" is true for the access token only — refresh tokens are checked against the database (appendix notes 06–07).

## Where To Store It

| Place | Safe? |
|---|---|
| `httpOnly` cookie | Best for browsers — JavaScript cannot read it — but it needs CSRF protection (an anti-forgery token), because the browser sends the cookie on every request, even a forged one |
| Memory (SPA variable) | OK — lost on refresh, but safe from XSS theft |
| `localStorage` | Bad — any script on the page can steal it |
| In the URL | Never — URLs end up in logs |

Note: this repo uses `Authorization: Bearer` tokens, not cookies, so the CSRF risk of cookies does not apply here — but the moment you switch to cookies, you must add CSRF protection.

## The 7 Mistakes

1. **Short secret?** No — use a long random secret, at least 32 characters.
2. **Secret in code?** Never. User Secrets in dev, environment variables in production.
3. **Password in the token?** Never. Tokens are readable by anyone.
4. **Token never expires?** Never. 15 minutes is a good start.
5. **Trust the `role` claim blindly?** Check it against your rules on every request.
6. **Same secret for dev and production?** Never. Different secret per place.
7. **No HTTPS?** Then the token travels in plain text. Always HTTPS in production.

## Quick Check (C#)

```csharp
// Make a token (login) — issuer and audience must match what the app validates,
// or the token fails with IDX10205. The key comes from configuration, never from code.
// The expiry comes from TimeProvider, not DateTime.UtcNow, so tests can freeze the clock.
var key = new SymmetricSecurityKey(
    Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!));
var token = new JwtSecurityToken(
    issuer: builder.Configuration["Jwt:Issuer"],
    audience: builder.Configuration["Jwt:Audience"],
    claims: [new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
             new Claim("role", "Customer")],
    expires: TimeProvider.System.GetUtcNow().AddMinutes(15).UtcDateTime,
    signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

// Read a token (register the auth handler first, then the middleware)
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // MapInboundClaims = false keeps claims exactly as I wrote them in
        // the token. My token carries "sub" and "role", so I read those
        // short names. I also set NameClaimType = "sub" and
        // RoleClaimType = "role", so IsInRole and RequireRole work from
        // the same names.
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = key,
            NameClaimType = "sub",
            RoleClaimType = "role",
            // ClockSkew = Zero: the 5-minute default lets an expired token pass.
            ClockSkew = TimeSpan.Zero
        };
    });

app.UseAuthentication();
app.UseAuthorization();
```

Order matters: `AddAuthentication`/`AddJwtBearer` in `Program.cs` first, then `UseAuthentication()`, then `UseAuthorization()`.
