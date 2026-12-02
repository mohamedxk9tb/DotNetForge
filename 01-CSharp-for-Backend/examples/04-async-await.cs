// Example 04 - Async and Await
// Replace the contents of the Program.cs of a project created with "dotnet new console", then run it with: dotnet run
// await frees the thread while the code waits. Never use async void.

using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));

try
{
    await ProcessOrderAsync(1, cts.Token);
    await ProcessOrderAsync(2, cts.Token);
}
catch (OperationCanceledException)
{
    Console.WriteLine("The work was cancelled before it finished.");
}

// Run two independent calls at the same time, then wait for both.
// The two calls are fake and independent: ChargeAsync does not need the
// loaded order. In a real checkout the charge depends on the loaded
// order, so I would await the load first and only charge after it succeeds.
static async Task ProcessOrderAsync(int orderId, CancellationToken token)
{
    Task<string> orderTask = LoadOrderAsync(orderId, token);
    Task<bool> chargeTask = ChargeAsync(orderId, token);

    try
    {
        await Task.WhenAll(orderTask, chargeTask);
    }
    catch (OperationCanceledException)
    {
        // Cancellation is not a failure I handle here: I let it rise
        // to the outer catch, which reports it.
        throw;
    }
    catch (Exception ex)
    {
        // One call failed. I say which one, and I do not pretend both ran.
        Console.WriteLine($"Order {orderId} failed: {ex.GetType().Name}: {ex.Message}");
        Console.WriteLine($"Load done: {orderTask.IsCompletedSuccessfully}, charge done: {chargeTask.IsCompletedSuccessfully}");
        return;
    }

    string orderName = await orderTask;
    bool charged = await chargeTask;
    Console.WriteLine($"{orderName} charged: {charged}");
}

// Simulate loading an order from a database.
static async Task<string> LoadOrderAsync(int orderId, CancellationToken token)
{
    await Task.Delay(300, token);
    return $"Order {orderId}";
}

// Simulate a slow call to a payment service.
static async Task<bool> ChargeAsync(int orderId, CancellationToken token)
{
    await Task.Delay(500, token); // Wait without blocking a thread.
    Console.WriteLine($"Charged order {orderId}");
    return true;
}
