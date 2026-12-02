// Example 03 - LINQ and Collections
// Replace the contents of the Program.cs of a project created with "dotnet new console", then run it with: dotnet run
// LINQ is lazy. The query runs only when you use its result.

var orders = new List<Order>
{
    new(1, "Sara", 100m, true),
    new(2, "Omar", 250m, true),
    new(3, "Sara", 50m, false),
    new(4, "Omar", 75m, true),
    new(5, "Lina", 300m, true),
};

// Where filters. Select shapes the result. OrderByDescending sorts.
var paidTotals = orders
    .Where(o => o.IsPaid)
    .GroupBy(o => o.Customer)
    .Select(g => new { Customer = g.Key, Total = g.Sum(o => o.Total) })
    .OrderByDescending(x => x.Total)
    .ToList();

foreach (var row in paidTotals)
{
    Console.WriteLine($"{row.Customer}: {row.Total}");
}

// FirstOrDefault returns null when nothing matches. Handle that null.
var bigOrder = orders.FirstOrDefault(o => o.Total > 200);
Console.WriteLine(bigOrder?.Customer ?? "No big order");

// Any answers a yes or no question without building a list.
bool hasUnpaid = orders.Any(o => !o.IsPaid);
Console.WriteLine($"Has unpaid: {hasUnpaid}");

// List<T>.Count is a property, not a walk: O(1). Count() is only slow on
// a lazy sequence, where it has to walk every item.
Console.WriteLine($"Orders in list: {orders.Count}");

// The largest paid order, or null when there is no paid order.
var largest = orders.Where(o => o.IsPaid).OrderByDescending(o => o.Total).FirstOrDefault();
Console.WriteLine(largest is null ? "No paid orders" : $"Largest: {largest.Customer} - {largest.Total}");

public sealed record Order(int Id, string Customer, decimal Total, bool IsPaid);
