# 07 — JWT Traps

## TL;DR

Three small defaults broke my auth: an expired token still worked for 5 minutes, I read the wrong claim name for my user id, and I could not test expiry at all. I set `ClockSkew` to zero, mint short claim names and read them back by those names, and read time from `TimeProvider`.

## The problem I hit

I logged a user out, then called an endpoint with their old token. It worked — the token had expired 3 minutes earlier. Then `User.FindFirst("sub")` gave null: my token never carried `sub` at all, because I had minted it with `ClaimTypes.NameIdentifier`, so it carried the long name instead. Then I wrote an expiry test and could not make time pass without a real wait. Three traps, one note.

## How it works

### ClockSkew: the 5-minute grace I never asked for

`TokenValidationParameters` allows a 5-minute clock skew by default, so an expired token still passes for 5 more minutes — a third of a 15-minute token's life, and a logout takes 5 minutes to bite. I set `ClockSkew = TimeSpan.Zero` and keep my server clocks in sync instead.

### Claim mapping: claims arrive as I wrote them

`MapInboundClaims` is true by default, so the handler replaces JWT claims on the way in: `sub` is replaced by `ClaimTypes.NameIdentifier` and `role` by `ClaimTypes.Role` — each claim is kept under one name only, the long one, never under two names. Then `User.FindFirst("sub")` returns null. I set `options.MapInboundClaims = false`, so claims arrive exactly as I wrote them in the token — no renaming. But that alone does not fix a wrong name: my token must actually carry `sub` and `role`. I mint them with `JwtRegisteredClaimNames.Sub` and `"role"`, and read them back with `FindFirstValue("sub")` and `FindFirstValue("role")`. I also set `NameClaimType = "sub"` and `RoleClaimType = "role"`, so `IsInRole`, `RequireRole`, and SignalR's `Context.UserIdentifier` all work from the same short names. If a token from outside carries the long names instead, I read those long names — or point `NameClaimType` and `RoleClaimType` at them.

### The clock: I inject it, I freeze it in tests

`DateTime.UtcNow` cannot be frozen in a test, so an expiry test needs a real wait or a hack. I inject `TimeProvider` (`TimeProvider.System`) and read `_time.GetUtcNow()` when I sign a token. In tests I swap in a `FakeTimeProvider` and move time forward — no waiting.

```csharp
// The secret comes from config (User Secrets in dev), never from code.
var jwtKey = builder.Configuration["Jwt:Key"]!;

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
            NameClaimType = "sub",
            RoleClaimType = "role",
            ClockSkew = TimeSpan.Zero // default is 5 minutes: an expired token still passes
        };
    });
```

> 💡 **Why this matters:** all three traps pass every happy-path test — the bug only shows up at expiry, at logout, or in production.

## What can go wrong

- I set `ClockSkew` to zero but my servers drift by minutes. Good tokens fail. I sync clocks instead of adding skew back.
- I turn mapping off but my token still carries the long `ClaimTypes.*` names, so `sub` finds nothing. I mint `sub` and `role` and read them by those names — one rule, everywhere.
- I inject `TimeProvider` in the service but call `DateTime.UtcNow` in one handler. That handler is untestable — I search for `DateTime.UtcNow` and replace every use.

> ⚠️ **Watch out:** `ClockSkew = TimeSpan.Zero` does not fix a broken clock: if my server clock is 10 minutes behind, good tokens fail and expired tokens pass. I fix the clock, not the setting.

## When to use it

| Situation | My choice |
|---|---|
| Short-lived token (15 minutes) | `ClockSkew` zero — 5 minutes is a third of its life |
| I read claims by their JWT names | `MapInboundClaims = false`, tokens minted with `sub` / `role`, `NameClaimType` / `RoleClaimType` set |
| I test expiry or any time rule | `TimeProvider`, with `FakeTimeProvider` in tests |
| Two servers with drifting clocks | I sync the clocks — I never add skew back |

## Try it

1. I log in, move fake time forward 16 minutes in a test, and call `/me` at once. With zero skew it fails at once, not 5 minutes later. I never wait 15 real minutes.
2. I decode the token, check it carries `sub` and `role`, then read `User.FindFirst("sub")` in a test endpoint. With mapping off and the token minted with `sub`, it finds the claim.
3. I write a test with `FakeTimeProvider`, move time forward 16 minutes, and check validation rejects the token.

The test endpoint for Try-it 2:

```csharp
// A test endpoint: it shows what the token really carries.
app.MapGet("/debug/claims", (ClaimsPrincipal user) =>
{
    var sub = user.FindFirst("sub")?.Value;
    var role = user.FindFirst("role")?.Value;
    return Results.Ok(new { Sub = sub, Role = role });
}).RequireAuthorization();
```

> 📌 **Remember:** defaults are not safe choices. I read what each default does, and I set the ones that protect my users.

## Exit checklist

- [ ] `ClockSkew` is zero, and my server clocks are in sync.
- [ ] `MapInboundClaims` is false, my tokens carry `sub` and `role`, and I read them by name.
- [ ] No `DateTime.UtcNow` is left in auth code — `TimeProvider` only.
- [ ] My expiry test moves fake time, it never waits in real time.

---

← Previous: [JWT Auth](01-jwt-auth.md) | [Next: Roles and Authorization →](02-roles-authorization.md) | [↑ Level contents](../README.md)

Task: [task1.md](../tasks/task1.md) | Example: [01-jwt-auth.cs](../examples/01-jwt-auth.cs)
