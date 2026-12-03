// Order model — business rules live here, not in the controller.
// The total is computed from the lines, so it can never go out of sync.

namespace EcommerceApi.Models;

public sealed record OrderLine(Guid ProductId, string ProductName, decimal Price, int Quantity)
{
    // EF Core stores the lines of an order in their own table with the
    // composite key (OrderId, Id). The shadow "Id" it used to invent
    // for this record never got a value on SQLite, so every order
    // save failed with "NOT NULL constraint failed: OrderLine.Id" —
    // no order was ever saved through this API. An explicit Guid key,
    // made here when the line is made, gives the insert a real value
    // on every provider. It is not part of the API: the DTO still
    // carries only the product data.
    public Guid Id { get; init; } = Guid.NewGuid();
}

public sealed class Order
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string CustomerName { get; init; }

    // The owner of this order: the short "sub" claim from the caller's
    // token (see Api/Program.cs). Only the owner — or an Admin — can
    // read, list, or cancel it. Immutable (init-only): an order never
    // changes hands after it is created.
    public required string UserId { get; init; }
    public List<OrderLine> Lines { get; init; } = new();
    public string Status { get; set; } = "Created";
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;

    public decimal Total => Lines.Sum(l => l.Price * l.Quantity);

    public static Order Create(string customerName, string userId, List<OrderLine> lines)
    {
        if (string.IsNullOrWhiteSpace(customerName))
            throw new ArgumentException("Customer name is required.", nameof(customerName));
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("User id is required.", nameof(userId));
        if (lines.Count == 0)
            throw new ArgumentException("An order needs at least one item.", nameof(lines));
        if (lines.Any(l => l.Price <= 0 || l.Quantity <= 0))
            throw new ArgumentException("Price and quantity must be positive.", nameof(lines));

        return new Order { CustomerName = customerName, UserId = userId, Lines = lines };
    }
}
