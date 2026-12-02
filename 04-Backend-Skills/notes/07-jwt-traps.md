# 07 — JWT Traps

## TL;DR

Three small defaults broke my auth. An expired token still worked for 5 minutes, `sub` vanished from my claims, and I could not test expiry at all. I set `ClockSkew` to zero, turn claim mapping off, and read time from `TimeProvider`.

## The problem I hit

I logged a user out, then called an endpoint with their old token. It worked. I checked the expiry: the token had expired 3 minutes earlier. Then I tried `User.FindFirst("sub")` and got null — even though the token clearly had a `sub` claim. Then I wrote an expiry test and could not make time pass without a real wait. Three traps, one note.

## How it works

### ClockSkew: the 5-minute grace I never asked for

`TokenValidationParameters` allows a 5-minute clock skew by default, so an expired token still passes for 5 more minutes. On a 15-minute token that is a third of its life, and a logout takes 5 minutes to bite. I set `ClockSkew = TimeSpan.Zero` and keep my server clocks in sync instead.

### Claim mapping: `sub` becomes something else

`MapInboundClaims` is true by default, so the handler renames JWT claims on the way in: `sub` becomes `ClaimTypes.NameIdentifier`, `role` becomes `ClaimTypes.Role`. Then `User.FindFirst("sub")` returns null, and I get the same claim under two names. I set `options.MapInboundClaims = false` and read the standard JWT names (`sub`, `role`) as they are.

### The clock: I inject it, I freeze it in tests

`DateTime.UtcNow` cannot be frozen in a test, so an expiry test needs a real wait or a hack. I inject `TimeProvider` (`TimeProvider.System`) and read `_time.GetUtcNow()` when I sign a token. In tests I swap in a `FakeTimeProvider` and move time forward — no waiting, no hack.

```csharp
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<AuthService>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "DotNetForge",
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "DotNetForge-Api",
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.Zero // default is 5 minutes: an expired token still passes
        };
    });
```

> 💡 **Why this matters:** all three traps pass every happy-path test. The token works, the login works — the bug only shows up at expiry, at logout, or in production.

## What can go wrong

- I set `ClockSkew` to zero but my servers drift by minutes. Good tokens fail. I sync clocks instead of adding skew back.
- I turn mapping off but my old code reads `ClaimTypes.NameIdentifier`. It finds nothing. After I turn it off, I read `sub` — one rule, everywhere.
- I inject `TimeProvider` in the service but call `DateTime.UtcNow` in one handler. That handler is untestable — I search for `DateTime.UtcNow` and replace every use.

> ⚠️ **Watch out:** `ClockSkew = TimeSpan.Zero` does not fix a broken clock. If my server clock is 10 minutes behind, good tokens fail and expired tokens pass. I fix the clock, not the setting.

## When to use it

| Situation | My choice |
|---|---|
| Short-lived token (15 minutes) | `ClockSkew` zero — 5 minutes is a third of its life |
| I read claims by their JWT names | `MapInboundClaims = false` |
| I test expiry or any time rule | `TimeProvider`, with `FakeTimeProvider` in tests |
| Two servers with drifting clocks | I sync the clocks — I never add skew back |

## Try it

1. I log in, wait for the token to expire, and call `/me` at once. With zero skew it fails at once, not 5 minutes later.
2. I decode the token, then I read `User.FindFirst("sub")` in a test endpoint. With mapping off, it finds the claim.
3. I write a test with `FakeTimeProvider`, move time forward 16 minutes, and check that validation rejects the token.

> 📌 **Remember:** defaults are not safe choices. I read what each default does, and I set the ones that protect my users.

## Exit checklist

- [ ] `ClockSkew` is zero, and my server clocks are in sync.
- [ ] `MapInboundClaims` is false, and I read `sub` and `role` by name.
- [ ] No `DateTime.UtcNow` is left in auth code — `TimeProvider` only.
- [ ] My expiry test moves fake time, it never waits in real time.

---

← Previous: [JWT Auth](01-jwt-auth.md) | [Next: Roles and Authorization →](02-roles-authorization.md) | [↑ Level contents](../README.md)
