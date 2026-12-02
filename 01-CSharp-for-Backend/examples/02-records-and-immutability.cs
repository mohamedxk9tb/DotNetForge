// Example 02 - Records and Immutability
// Replace the contents of the Program.cs of a project created with "dotnet new console", then run it with: dotnet run
// Positional properties are init-only: I set them at creation, then they
// are read-only. with creates a new version. The old one does not change.
// Status is an enum, not a string: a typo cannot become a new status.

var order = new Order(1, "Sara", 100m, OrderStatus.Created);

// with creates a new record. The old one does not change.
var paidOrder = order with { Status = OrderStatus.Paid };
var shippedOrder = paidOrder with { Status = OrderStatus.Shipped };

Console.WriteLine(order.Status); // Created
Console.WriteLine(paidOrder.Status); // Paid
Console.WriteLine(shippedOrder.Status); // Shipped

// Records compare by value, not by reference.
var sameOrder = new Order(1, "Sara", 100m, OrderStatus.Created);
Console.WriteLine(order == sameOrder); // True
Console.WriteLine(order == paidOrder); // False

var summary = new OrderSummary(1, 100m, true);
Console.WriteLine(summary.Label);

// Keep a history of every version. No version is ever changed.
var history = new List<Order> { order, paidOrder, shippedOrder };
foreach (var item in history)
{
    Console.WriteLine($"{item.Id}: {item.Status} - {item.Total}");
}

public enum OrderStatus
{
    Created,
    Paid,
    Shipped,
    Cancelled
}

public sealed record Order(int Id, string CustomerName, decimal Total, OrderStatus Status);

// A record with a computed value. It reads from the other properties.
public sealed record OrderSummary(int Id, decimal Total, bool IsPaid)
{
    public string Label => IsPaid ? $"Order {Id} is paid" : $"Order {Id} is waiting";
}
