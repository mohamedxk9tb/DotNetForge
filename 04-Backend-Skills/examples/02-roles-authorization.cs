// Example 02 - Roles and Authorization
// SNIPPET, not a runnable project: copy RoleEndpoints into a Minimal API
// project with the JWT setup from example 01 to run it.
// .NET 10, C# 14, nullable enabled.
// Use with the JWT setup from example 01. The role comes from the signed token.
// I use ConcurrentDictionary, not List: many requests read and write
// these at the same time, and a shared List is not thread-safe.

using System.Collections.Concurrent;
using System.Security.Claims;

public static class Roles
{
    public const string Admin = "Admin";
    public const string User = "User";
}

public sealed record Product(int Id, string Name, decimal Price);

// Order has a UserId: the owner of the order. I define it here,
// before I use it in the ownership check below.
public sealed record Order(int Id, string UserId, decimal Total);

public static class RoleEndpoints
{
    // Call this from Program.cs after AddAuthorization and UseAuthentication:
    // RoleEndpoints.Map(app, products, orders);
    public static void Map(
        WebApplication app,
        ConcurrentDictionary<int, Product> products,
        ConcurrentDictionary<int, Order> orders)
    {
        // One named policy, reused on every admin endpoint.
        // Add it in Program.cs before this call:
        // builder.Services.AddAuthorization(o => o.AddPolicy("AdminOnly",
        //     p => p.RequireRole(Roles.Admin)));

        app.MapGet("/products", () => Results.Ok(products.Values));

        app.MapPost("/products", (Product product) =>
        {
            products[product.Id] = product;
            return Results.Created($"/products/{product.Id}", product);
        }).RequireAuthorization("AdminOnly");

        app.MapDelete("/products/{id:int}", (int id) =>
        {
            if (!products.TryRemove(id, out _)) return Results.NotFound();
            return Results.NoContent();
        }).RequireAuthorization("AdminOnly");

        // Owner or Admin. No one else.
        app.MapGet("/orders/{id:int}", (int id, ClaimsPrincipal user) =>
        {
            if (!orders.TryGetValue(id, out var order)) return Results.NotFound();

            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            var isAdmin = user.IsInRole(Roles.Admin);
            if (!isAdmin && order.UserId != userId) return Results.Forbid();

            return Results.Ok(order);
        }).RequireAuthorization();
    }
}
