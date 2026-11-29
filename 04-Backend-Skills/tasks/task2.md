# Task 2 — Add Roles: Admin vs User

**Note:** `notes/02-roles-authorization.md`
**Example:** `examples/02-roles-authorization.cs`
**Time:** 45-60 minutes

## Goal

Protect a product API by role. Admin can create and delete products. User can only read products. A user must not read another user's order.

## Steps

1. Start from your Task 1 project, or from the auth-store-api project.
2. Make login return a role. Use two demo users: `admin` with role `Admin`, and `sara` with role `User`.
3. Add an `AdminOnly` policy in `Program.cs` with `RequireRole("Admin")`.
4. Add an in-memory list of products and a list of orders. Give each order a `UserId`.
5. Protect the endpoints:
   - `GET /products` — open to all, or any logged-in user.
   - `POST /products` — `AdminOnly`.
   - `DELETE /products/{id}` — `AdminOnly`.
   - `GET /orders/{id}` — any logged-in user, but only the owner or an Admin.
6. In `GET /orders/{id}`, read the user id from the token claims. Compare it with `order.UserId`. Return `Forbid()` if it is not the owner and not an Admin.
7. Test all three cases for each protected endpoint: no token, User token, Admin token. Write the expected result before you run each test.

## Acceptance Criteria

- [ ] Admin can create a product (`201`). User gets `403`.
- [ ] Admin can delete a product (`204`). User gets `403`.
- [ ] No token on a protected endpoint returns `401`.
- [ ] User can read their own order (`200`). User gets `403` on another user's order.
- [ ] Admin can read any order (`200`).
- [ ] No endpoint trusts a `userId` from the body or query string. The id comes from the token.
- [ ] Role names are used consistently. No `"admin"` vs `"Admin"` mix.

## Senior Review Checklist

- [ ] Is every endpoint protected, or is there an open endpoint by mistake?
- [ ] Is the role check before the handler code, not only inside it?
- [ ] Is ownership checked for user-owned data, not only the role?
- [ ] Is there a test for `403`? Is there a test for `401`?
- [ ] Would a new endpoint added tomorrow be protected by default, or open by default?
- [ ] Are role strings in one place (a constant or a policy), not copied in ten places?
