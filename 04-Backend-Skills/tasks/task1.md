# Task 1 — Add JWT Login to a Store API

**Note:** `notes/01-jwt-auth.md` (and `notes/07-jwt-traps.md` for the ClockSkew and claim traps)
**Example:** `examples/01-jwt-auth.cs`
**Time:** 45-60 minutes

## Goal

Add a working login endpoint to a Minimal API. A user logs in with a name and password, gets a JWT token, and uses that token to call a protected endpoint. An expired or wrong token must fail.

## Steps

1. Create a new Minimal API project with .NET 10, or use your Level 2 project.
2. Add the package `Microsoft.AspNetCore.Authentication.JwtBearer`.
3. Add a `Jwt` section to `appsettings.json` with `Issuer` and `Audience` (two different values). Do not put a real secret here — `Jwt:Key` stays out of committed config.
4. Set the real dev secret with User Secrets: `dotnet user-secrets set "Jwt:Key" "a-long-random-dev-secret-at-least-32-chars"`.
5. Create `AuthService` with a `CreateToken` method. Token life: 15 minutes. Claims: user id, name, and role.
6. Add `AddAuthentication` and `AddJwtBearer` in `Program.cs`. Set `ValidateIssuer`, `ValidateAudience`, `ValidateLifetime`, and `ValidateIssuerSigningKey` to `true`. Set `ClockSkew` to zero.
7. Add `UseAuthentication()` and `UseAuthorization()` before your endpoints.
8. Add the demo user: read the name and password from User Secrets (`DemoUsers:Admin:UserName` and `DemoUsers:Admin:Password`) — never put a plain-text password in code.
9. At startup, hash the password with `PasswordHasher<DemoUser>` and keep only the hash.
10. Add `POST /login`. Check the typed password with `VerifyHashedPassword` — never compare a password with `==`. If the login is wrong, return `401` with `{ Error = "Invalid login." }`.
11. Add `GET /me` with `RequireAuthorization()`. Return the user name and role from the token claims.
12. Test with curl: login, copy the token, call `/me` with the token, then call `/me` with no token, then with a changed token.

## Acceptance Criteria

- [ ] `POST /login` with correct demo login returns a JWT token.
- [ ] `POST /login` with a wrong password returns `401` with `{ "Error": "Invalid login." }`.
- [ ] `GET /me` with a valid token returns `200` and the user name and role.
- [ ] `GET /me` with no token returns `401`.
- [ ] `GET /me` with a changed token returns `401`.
- [ ] The token expires after 15 minutes (check the `exp` claim by decoding the payload locally — see note 01, Try-it 2).
- [ ] No secret and no plain-text password is written in code. The secret comes from config / User Secrets, and demo passwords are hashed at startup with `PasswordHasher`.
- [ ] The token contains only id, name, and role. No password, no secret data.

## My Review Checklist

- [ ] Is the secret long and random, and is it outside the code?
- [ ] Is the token life short? Is there a plan for refresh tokens later?
- [ ] Are all validation flags on? Is `ClockSkew` zero?
- [ ] Does the login error leak if the user name exists? It must not.
- [ ] Is `UseAuthentication()` before `UseAuthorization()`, and both before the endpoints?
- [ ] Is the password hashed with `PasswordHasher`? A plain-text password check is never acceptable, not even in a demo.
- [ ] Is there a test for an expired token? (see note 07, Try-it 3)
