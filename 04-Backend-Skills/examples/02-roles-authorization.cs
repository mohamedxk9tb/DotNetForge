// Example 02 - Roles and Authorization
// .NET 10, C# 14, nullable enabled.
// Use with the JWT setup from example 01. The role comes from the signed token.

using System.Security.Claims;

public static class Roles
{
    public const string Admin = "Admin";
    public const string User = "User";
}

public sealed record Product(int Id, string Name, decimal Price);

public sealed record Order(int Id, string UserId, decimal Total);

public static class RoleEndpoints
{
    // Call this from Program.cs after AddAuthorization and UseAuthentication:
    // RoleEndpoints.Map(app, products, orders);
    public static void Map(
        WebApplication app,
        List<Product> products,
        List<Order> orders)
    {
        // One named policy, reused on every admin endpoint.
        // Add it in Program.cs before this call:
        // builder.Services.AddAuthorization(o => o.AddPolicy("AdminOnly",
        //     p => p.RequireRole(Roles.Admin)));

        app.MapGet("/products", () => Results.Ok(products));

        app.MapPost("/products", (Product product) =>
        {
            products.Add(product);
            return Results.Created($"/products/{product.Id}", product);
        }).RequireAuthorization("AdminOnly");

        app.MapDelete("/products/{id:int}", (int id) =>
        {
            var product = products.FirstOrDefault(p => p.Id == id);
            if (product is null) return Results.NotFound();
            products.Remove(product);
            return Results.NoContent();
        }).RequireAuthorization("AdminOnly");

        // Owner or Admin. No one else.
        app.MapGet("/orders/{id:int}", (int id, ClaimsPrincipal user) =>
        {
            var order = orders.FirstOrDefault(o => o.Id == id);
            if (order is null) return Results.NotFound();

            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            var isAdmin = user.IsInRole(Roles.Admin);
            if (!isAdmin && order.UserId != userId) return Results.Forbid();

            return Results.Ok(order);
        }).RequireAuthorization();
    }
}
