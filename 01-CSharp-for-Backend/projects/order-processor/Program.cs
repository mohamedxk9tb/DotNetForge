// Order Processor - Level 1 project
// Run with: dotnet run
// This app uses all six Level 1 topics: records, nullable, LINQ, async, exceptions, pattern matching.

using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));

try
{
    List<Order> orders = await LoadOrdersAsync(cts.Token);

    // LINQ: total paid sales per customer, sorted largest first.
    var paidTotals = orders
        .Where(o => o.IsPaid)
        .GroupBy(o => o.CustomerName)
        .Select(g => new { Customer = g.Key, Total = g.Sum(o => o.FinalTotal) })
        .OrderByDescending(x => x.Total)
        .ToList();

    Console.WriteLine("Paid sales per customer:");
    foreach (var row in paidTotals)
    {
        Console.WriteLine($"{row.Customer}: {row.Total}");
    }

    // Pattern matching: describe each order in one line.
    foreach (var order in orders)
    {
        Console.WriteLine(Describe(order));
    }

    // Records: mark the first unpaid order as paid by creating a new version.
    Order? unpaid = orders.FirstOrDefault(o => !o.IsPaid);
    if (unpaid is not null)
    {
        Order paidOrder = unpaid with { Status = OrderStatus.Paid, IsPaid = true };
        bool charged = await ChargeAsync(paidOrder, cts.Token);
        Console.WriteLine($"{Describe(paidOrder)} Charged: {charged}");
        Console.WriteLine($"Old version still says: {unpaid.Status}");
    }

    // Nullable: print the discount code, or a clear message when it is null.
    foreach (var order in orders)
    {
        Console.WriteLine($"Order {order.Id}: code {order.DiscountCode ?? "NONE"}, final total {order.FinalTotal}");
    }
}
catch (OperationCanceledException)
{
    Console.WriteLine("Order processing was cancelled.");
}
catch (Exception ex)
{
    Console.WriteLine($"Unexpected error: {ex.GetType().Name}: {ex.Message}");
    throw;
}

// Simulate loading orders from a database.
static async Task<List<Order>> LoadOrdersAsync(CancellationToken token)
{
    await Task.Delay(300, token);
    return new List<Order>
    {
        // Order 1 is Paid, not Created: a paid order cannot sit in Created.
        new(1, "Sara", 100m, OrderStatus.Paid, "SAVE10", true),
        new(2, "Omar", 250m, OrderStatus.Paid, null, true),
        new(3, "Sara", 50m, OrderStatus.Created, null, false),
        // Lina's order is 700 with SAVE20, so its final total is 560:
        // over 500, so the "large paid order" arm in Describe runs.
        new(4, "Lina", 700m, OrderStatus.Paid, "SAVE20", true),
    };
}

// Simulate charging one order with a payment service.
static async Task<bool> ChargeAsync(Order order, CancellationToken token)
{
    if (order.FinalTotal <= 0)
    {
        throw new ArgumentOutOfRangeException(nameof(order), "Order total must be more than zero.");
    }

    await Task.Delay(500, token);
    Console.WriteLine($"Charged order {order.Id} for {order.FinalTotal}");
    return true;
}

static string Describe(Order order) => order switch
{
    { Status: OrderStatus.Cancelled } => $"Order {order.Id} was cancelled.",
    { Status: OrderStatus.Paid, FinalTotal: > 500 } => $"Order {order.Id} is a large paid order.",
    { Status: OrderStatus.Paid } => $"Order {order.Id} is paid.",
    { Status: OrderStatus.Shipped } => $"Order {order.Id} is on its way.",
    { IsPaid: false, Total: 0 } => $"Order {order.Id} is free and unpaid.",
    _ => $"Order {order.Id} is in state {order.Status}."
};
