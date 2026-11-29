// Example 02 - Records and Immutability
// Run with: dotnet run
// A record is immutable. with creates a new version. The old one does not change.

var order = new Order(1, "Sara", 100m, "Created");

// with creates a new record. The old one does not change.
var paidOrder = order with { Status = "Paid" };
var shippedOrder = paidOrder with { Status = "Shipped" };

Console.WriteLine(order.Status); // Created
Console.WriteLine(paidOrder.Status); // Paid
Console.WriteLine(shippedOrder.Status); // Shipped

// Records compare by value, not by reference.
var sameOrder = new Order(1, "Sara", 100m, "Created");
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

// A record is immutable by default. Values are set once, at creation.
public sealed record Order(int Id, string CustomerName, decimal Total, string Status);

// A record with a computed value. It reads from the other properties.
public sealed record OrderSummary(int Id, decimal Total, bool IsPaid)
{
    public string Label => IsPaid ? $"Order {Id} is paid" : $"Order {Id} is waiting";
}
