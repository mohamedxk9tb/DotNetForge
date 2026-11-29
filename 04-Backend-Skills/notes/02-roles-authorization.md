# 02 — Roles and Authorization

## The real problem

A store API had login. Every logged-in user could call every endpoint. A normal user found the delete endpoint by guessing the URL. One request deleted a product. Another request changed a price to zero.

Login is not enough. Login says who you are. It does not say what you can do. That second question is authorization. Without it, every user is an admin.

This is a common production bug. The team checks "is the user logged in?" and forgets to check "is this user allowed to do this?" The fix must be on the server, on every endpoint, every time.

## Options

**Option A: Role check in code.** Inside each endpoint, write `if (user.Role != "Admin") return Results.Forbid();`. This is clear at first. It gets messy fast. The same check repeats in many places. One forgotten check is a security hole.

**Option B: Attribute and policy check.** Use `[Authorize(Roles = "Admin")]` or `RequireAuthorization("AdminOnly")`. ASP.NET Core checks the role before your code runs. The rule is visible at the top of the endpoint. This is cleaner and harder to forget.

**Option C: Claims and policies.** Use a policy such as "CanEditProduct" that checks more than a role. For example, a user can edit only their own order. This is more flexible. It needs more setup, but it fits real rules better.

## Trade-offs

Inline checks are simple, but they repeat and they are easy to miss. Attributes are clean and central, but a simple role is not enough for complex rules. Policies are powerful, but they need more code and more tests.

## The senior decision and why

Use roles with `RequireAuthorization` on Minimal API endpoints, and use a policy when the rule is about ownership. Admin can create, update, and delete products. User can read products and create their own order. No one can edit another user's order.

Why? The check runs before the handler. Your handler code stays clean. The rule is easy to read in a code review. A new developer sees the rule at once, without reading the whole method.

Also check ownership inside the handler for user-owned data. A role says "User". Ownership says "this User". Both checks matter. A User role alone does not stop a user from reading another user's order.

## Code

```csharp
// Program.cs: define a policy for Admin only.
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireRole("Admin"));
});

// Public: anyone can read products.
app.MapGet("/products", () => Results.Ok(products));

// Admin only: create a product.
app.MapPost("/products", (Product product) =>
{
    products.Add(product);
    return Results.Created($"/products/{product.Id}", product);
}).RequireAuthorization("AdminOnly");

// Admin only, short form with a role name.
app.MapDelete("/products/{id:int}", (int id) =>
{
    var product = products.FirstOrDefault(p => p.Id == id);
    if (product is null) return Results.NotFound();
    products.Remove(product);
    return Results.NoContent();
}).RequireAuthorization("AdminOnly");

// User can read only their own order.
app.MapGet("/orders/{id:int}", (int id, ClaimsPrincipal user) =>
{
    var order = orders.FirstOrDefault(o => o.Id == id);
    if (order is null) return Results.NotFound();

    var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
    var isAdmin = user.IsInRole("Admin");

    // Owner or Admin. No one else.
    if (!isAdmin && order.UserId != userId) return Results.Forbid();

    return Results.Ok(order);
}).RequireAuthorization();
```

## Line-by-line walkthrough

`AddPolicy("AdminOnly", ...)` creates one named rule. You write the rule once and reuse it. If the rule changes, you change it in one place.

`RequireAuthorization("AdminOnly")` runs before the handler. If the user has no valid token, the result is `401`. If the token is valid but the role is wrong, the result is `403`. Learn the difference. It helps debugging a lot.

Inside the order endpoint, we read the user id from the token, not from the client.

The ownership check is the key: `order.UserId != userId` means "not your order". Return `Forbid()` in that case.

## What can go wrong in production

The most common bug is a missing check. A new endpoint is added, the developer forgets `RequireAuthorization`, and the endpoint is open to the world. A code review checklist must catch this. A test that calls the endpoint with no token must also catch it.

Use constants, such as `Roles.Admin`, instead of the string `"Admin"` in many places. One typo can open an admin endpoint.

A token with a stale role is another risk. If an admin is removed, their old token still says Admin until it expires. That is why short token life matters. It is also why a real system needs a revoke list or a check against the database for sensitive actions.

## How to debug it

Test three cases for every protected endpoint: no token, a User token, and an Admin token. Write the expected result for each case before you run the test. If the result is different, you found a bug.

Check the token claims first. Decode the token and look at the `role` claim. If the role is missing, the login code did not add it. If the role is wrong, the user store gave the wrong role.

Check the policy name. Log denials without logging the token.

## How a senior would review this in a PR

A senior would open the endpoint list and ask for each one: who can call this? Is the answer in code? Is there a test for a User trying an Admin action? Is there a test for a User trying to read another user's order?

A senior would check that no endpoint trusts a `userId` from the request body. The id must come from the token. A senior would also check that the admin check is not only in the front-end. Front-end checks are for user experience. Server checks are for security.

A senior would reject a PR that adds a new endpoint with no authorization, or that uses a role string in ten places with no constant.

## Common mistakes

- Checking login but not role or ownership.
- Putting the role check only in the front-end. The front-end can be bypassed in seconds.
- Trusting `userId` from the client body or query string.
- Using the string `"admin"` in one place and `"Admin"` in another place.
- Returning a full list of all users' orders to any logged-in user.
- Forgetting to test the `403` case. Only testing the happy path is not testing security.

Remember: authentication is "who are you?" Authorization is "what can you do?" You need both, on the server, on every endpoint.

---

← Previous: [JWT Auth](01-jwt-auth.md) | [Next: Caching with Redis →](03-caching-redis.md) | [↑ Level contents](../README.md)
