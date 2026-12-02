// Example 06 - Pattern Matching
// Replace the contents of the Program.cs of a project created with "dotnet new console", then run it with: dotnet run
// A switch expression is a table of rules. Put specific arms before general ones.

var orders = new[]
{
    new Order(1, 800m, OrderStatus.Paid, true),
    new Order(2, 50m, OrderStatus.Cancelled, false),
    new Order(3, 0m, OrderStatus.Created, false),
    new Order(4, 60m, OrderStatus.Paid, true),
    new Order(5, 40m, OrderStatus.Shipped, true),
};

foreach (var order in orders)
{
    Console.WriteLine(Describe(order));
}

Console.WriteLine(CheckValue(10));
Console.WriteLine(CheckValue(-5));
Console.WriteLine(CheckValue("Hi"));
Console.WriteLine(CheckValue(""));
Console.WriteLine(CheckValue(null));
Console.WriteLine(CheckValue(2.5));

static string Describe(Order order) => order switch
{
    // Property pattern: match on the properties of the object.
    { Status: OrderStatus.Cancelled } => $"Order {order.Id} was cancelled.",
    { Status: OrderStatus.Paid, Total: > 500 } => $"Order {order.Id} is a large paid order.",
    { Status: OrderStatus.Paid } => $"Order {order.Id} is paid.",
    { Status: OrderStatus.Shipped } => $"Order {order.Id} is on its way.",
    { Status: OrderStatus.Created, IsPaid: false, Total: 0 } => $"Order {order.Id} is free and unpaid.",
    { Status: OrderStatus.Created } => $"Order {order.Id} is created and waiting for payment."
    // No _ arm here. Every OrderStatus value has an arm, so the switch is
    // exhaustive and the compiler errors (CS8509) if I add a status and forget an arm.
};

static string CheckValue(object? value) => value switch
{
    // Type pattern: match on the type, then use the value.
    int n when n < 0 => "Negative number",
    int n => $"Number {n}",
    string s when s.Length == 0 => "Empty text",
    string s => $"Text: {s}",
    null => "No value",
    _ => "Unknown type"
};

public enum OrderStatus
{
    Created,
    Paid,
    Shipped,
    Cancelled
}

public sealed record Order(int Id, decimal Total, OrderStatus Status, bool IsPaid);
