# Task 6 — Add Rate Limiting

**Note:** `notes/06-rate-limiting.md`
**Example:** `examples/06-rate-limiting.cs`
**Time:** 30-45 minutes

## Goal

Protect the API from abuse. Login allows 5 tries per minute per IP. The general API allows 100 requests per minute per IP. The 6th login try returns `429`.

## Steps

1. Start from your store API with a login endpoint.
2. Add `AddRateLimiter` in `Program.cs`. Set `RejectionStatusCode` to `429`.
3. Copy the `OnRejected` handler from note 06: it reads the `Retry-After` metadata and writes the header, so a good client knows when to try again.
4. Add a `login` policy: fixed window, 5 permits, 1 minute, per IP, queue limit 0.
5. Add a `general` policy: fixed window, 100 permits, 1 minute, per IP, queue limit 0.
6. Add `UseRateLimiter()` before your endpoints.
7. Apply the policies: `RequireRateLimiting("login")` on `POST /login`, `RequireRateLimiting("general")` on `GET /products`.
8. Test login with a loop: send 6 login requests in 10 seconds. The first 5 must pass or fail with `401` (wrong password still counts), the 6th must return `429`.
9. Check the `Retry-After` header on the `429` response. Log `429` responses in your test notes.

## Acceptance Criteria

- [ ] 6th login request in one minute returns `429`.
- [ ] `GET /products` works normally under 100 requests per minute.
- [ ] The `429` response has a `Retry-After` header.
- [ ] Login is limited. (Register and password reset are not built in any level yet — limit them too if you add them.)
- [ ] A normal user flow does not hit the limit by mistake.
- [ ] `UseRateLimiter()` runs before the endpoints.

## My Review Checklist

- [ ] Why 5 per minute for login? Why 100 for the general API? Is the reason written down?
- [ ] Is the limit per IP or per user? What happens behind a proxy or NAT?
- [ ] Is there a test that proves the `429` happens?
- [ ] Does the client get `Retry-After` so it can back off?
- [ ] Is rate limiting the only defence, or is there also lockout, monitoring, and alerts?
- [ ] Would one bad IP block all users? Would one bad user block everyone?
