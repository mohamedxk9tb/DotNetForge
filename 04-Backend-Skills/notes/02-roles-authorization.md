# 02 — Roles and Authorization

## TL;DR

Login says who I am. It never says what I can do. I check the role on the server, before the handler runs — and for user-owned data, I check ownership too.

## The problem I hit

My store API had login. Every logged-in user could call every endpoint. A normal user found the delete endpoint by guessing the URL and deleted a product. One request, one product gone. I had checked "is the user logged in?" and forgotten "is this user allowed to do this?".

## How it works

I define my data first, so every example in this note is complete:

```csharp
// Role names in one place. I never write "Admin" as a string
// in ten places: one typo would open an admin endpoint.
public static class Roles
{
    public const string Admin = "Admin";
    public const string User = "User";
}

public sealed record Product(int Id, string Name, decimal Price);

// Order has a UserId: the owner of the order. I define it here,
// before I use it in the ownership check below.
public sealed record Order(int Id, string UserId, decimal Total);

// Demo data for this note.
var products = new ConcurrentDictionary<int, Product>();
var orders = new ConcurrentDictionary<int, Order>
{
    [1] = new Order(1, "2", 25.50m),
    [2] = new Order(2, "1", 999.99m),
};
```

```csharp
// Program.cs setup: auth must be registered before I use it.
// Validation is the same as note 01: issuer, audience, lifetime,
// and key all checked, MapInboundClaims = false,
// NameClaimType = "sub", RoleClaimType = "role", ClockSkew = zero.
var builder = WebApplication.CreateBuilder(args);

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
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)),
            NameClaimType = "sub",
            RoleClaimType = "role",
            ClockSkew = TimeSpan.Zero
        };
    });

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
```

```csharp
// Program.cs: one named policy, reused on every admin endpoint.
// Validation sets RoleClaimType = "role", so RequireRole reads the
// "role" claim from the token.
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireRole(Roles.Admin));
});

// Public: anyone can read products.
app.MapGet("/products", () => Results.Ok(products.Values));

// Admin only: create a product.
app.MapPost("/products", (Product product) =>
{
    products[product.Id] = product;
    return Results.Created($"/products/{product.Id}", product);
}).RequireAuthorization("AdminOnly");

// User can read only their own order.
app.MapGet("/orders/{id:int}", (int id, ClaimsPrincipal user) =>
{
    if (!orders.TryGetValue(id, out var order)) return Results.NotFound(new { Error = "Order not found." });

    var userId = user.FindFirstValue("sub");
    var isAdmin = user.IsInRole(Roles.Admin);

    // Owner or Admin. No one else.
    if (!isAdmin && order.UserId != userId) return Results.Forbid();

    return Results.Ok(order);
}).RequireAuthorization();

app.Run();
```

`ClaimsPrincipal` is the logged-in user, built from the token. `RequireAuthorization("AdminOnly")` runs before my handler. No valid token means `401`. A valid token with the wrong role means `403`. Inside the order endpoint, I read the user id from the token, not from the client — my token carries that id as `sub`, and validation sets `NameClaimType = "sub"`, so `IsInRole` reads the role from the `role` claim too — and the ownership check is the key: the role says "User", ownership says "this User". Both checks matter. A policy with a handler is the stronger form of the ownership check: it moves the rule out of the endpoint, so no endpoint can forget it. I keep the manual check here because it is the smallest working version, and I test it in Try-it 3.

> 💡 **Why this matters:** the role check runs before my code, so a forgotten `RequireAuthorization` cannot open an admin endpoint. The rule is visible at the top of the endpoint, and a reader of my code sees it at once. But the ownership check lives inside the handler: if I forget it, any logged-in user reads any order. The policy part is automatic; the ownership part is on me.

## What can go wrong

- A missing check: a new endpoint is added, the developer forgets `RequireAuthorization`, and the endpoint is open to the world. My own checklist must catch this, and a test that calls the endpoint with no token must catch it too.
- A token with a stale role: if I remove an admin, their old token still says Admin until it expires. Short token life limits this, and a real system needs a revoke list.
- Trusting a `userId` from the request body or query string. The id must come from the token.
- Using `"admin"` in one place and `"Admin"` in another. Constants stop this.

> ⚠️ **Watch out:** a front-end check is for user experience only. The front-end can be bypassed in seconds. The server check is the security.

## When to use it

| Situation | My choice |
|---|---|
| Admin-only action | `RequireAuthorization("AdminOnly")` with a policy |
| Any logged-in user | `RequireAuthorization()` |
| User-owned data (orders) | Role check + ownership check against the token id |

## Try it

1. I test three cases for every protected endpoint: no token, a User token, and an Admin token. I write the expected result before I run each test.
2. I decode the token and look at the `role` claim. If the role is missing, my login code did not add it.
3. I try to read another user's order as a normal user. I must get `403`.

> 📌 **Remember:** authentication is "who are you?" Authorization is "what can you do?" I need both, on the server, on every endpoint.

## Exit checklist

- [ ] Every endpoint has its authorization written down, or is open on purpose.
- [ ] Role names live in constants, not in copied strings.
- [ ] Ownership is checked for user-owned data, not only the role.
- [ ] I test the `401` case and the `403` case, not only the happy path.

---

← Previous: [JWT Traps](07-jwt-traps.md) | [Next: Caching with Redis →](03-caching-redis.md) | [↑ Level contents](../README.md)

Task: [task2.md](../tasks/task2.md) | Example: [02-roles-authorization.cs](../examples/02-roles-authorization.cs)
