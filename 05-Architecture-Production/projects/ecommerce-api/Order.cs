// Order model — business rules live here, not in the controller.
// The total is computed from the lines, so it can never go out of sync.

using System;
using System.Collections.Generic;
using System.Linq;

namespace EcommerceApi;

public sealed record OrderLine(Guid ProductId, string ProductName, decimal Price, int Quantity);

public sealed class Order
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string CustomerName { get; init; }
    public List<OrderLine> Lines { get; init; } = new();
    public string Status { get; set; } = "Created";
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;

    public decimal Total => Lines.Sum(l => l.Price * l.Quantity);

    public static Order Create(string customerName, List<OrderLine> lines)
    {
        if (string.IsNullOrWhiteSpace(customerName))
            throw new ArgumentException("Customer name is required.", nameof(customerName));
        if (lines.Count == 0)
            throw new ArgumentException("An order needs at least one item.", nameof(lines));
        if (lines.Any(l => l.Price <= 0 || l.Quantity <= 0))
            throw new ArgumentException("Price and quantity must be positive.", nameof(lines));

        return new Order { CustomerName = customerName, Lines = lines };
    }
}
