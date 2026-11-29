# 04 — Async and Await

## The real problem

Your API calls a payment service. The call takes 2 seconds. While it waits, the thread that handles the request does nothing. It just sits and waits. If 100 users pay at the same time, 100 threads sit and wait. Your server runs out of threads. New requests queue up. The site feels slow, then it stops answering. The CPU is almost idle. The problem is not the CPU. The problem is that threads are blocked waiting for the network. A backend spends most of its time waiting: for a database, for an API, for a file. Blocking a thread while you wait is a waste of your most limited resource.

## Options

Option 1: Do everything synchronously. Call the API, wait, then continue. The code is simple and easy to follow. It works for a small app with few users.

Option 2: Use `async` and `await` with `Task`. When the code waits for the network, the thread is freed to handle another request. When the answer comes back, the code continues.

Option 3: Start many tasks and wait for all of them with `Task.WhenAll`. This runs independent calls at the same time instead of one after another.

## Trade-offs

Option 1 is the easiest to write and debug. You lose scale. Each waiting request holds a thread. Under load, the server runs out of threads long before it runs out of CPU.

Option 2 costs a little syntax: `async Task`, `await`, and no `void` for async methods. You gain scale. The same server can handle many more waiting requests because threads are freed while they wait.

Option 3 is fast when calls do not depend on each other. You gain speed. You lose simplicity. If one call fails, you must decide what happens to the others. If you start too many calls at once, you can overload the service you call.

## The senior decision and why

Use Option 2 as the default for all I/O in a backend: database calls, HTTP calls, and file reads. Use Option 3 only for independent calls, and only after you know each call is safe to run in parallel. A senior does not make code async to make it faster for one user. They make it async so the server can serve many users at once. The rule is simple: if the code waits for something outside the process, it should be async. If it only does CPU work, keep it sync.

## Code

```csharp
// Simulate a slow call to a payment service.
static async Task<bool> ChargeAsync(int orderId, CancellationToken token)
{
    await Task.Delay(500, token); // Wait without blocking a thread.
    Console.WriteLine($"Charged order {orderId}");
    return true;
}

// Simulate loading an order from a database.
static async Task<string> LoadOrderAsync(int orderId, CancellationToken token)
{
    await Task.Delay(300, token);
    return $"Order {orderId}";
}

// Run two independent calls at the same time, then wait for both.
static async Task ProcessOrderAsync(int orderId, CancellationToken token)
{
    Task<string> orderTask = LoadOrderAsync(orderId, token);
    Task<bool> chargeTask = ChargeAsync(orderId, token);

    await Task.WhenAll(orderTask, chargeTask);

    Console.WriteLine($"{orderTask.Result} charged: {chargeTask.Result}");
}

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
```

## Line-by-line walkthrough

`static async Task<bool> ChargeAsync(...)` returns a `Task<bool>`. The `async` keyword lets the method use `await` inside it. The method returns a task that will hold a `bool` when it finishes.

`await Task.Delay(500, token);` pauses this method for 500 milliseconds. It does not block the thread. The thread goes back to the pool and can serve another request.

`CancellationToken token` lets the caller cancel the work. `Task.Delay` checks the token and throws `OperationCanceledException` if cancellation is requested.

`Task<string> orderTask = LoadOrderAsync(...)` starts the load and returns a task at once. It does not wait. The next line starts the charge at the same time. Both run together.

`await Task.WhenAll(orderTask, chargeTask);` waits until both tasks finish. Only then does the code continue to print the result.

`using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));` creates a token that cancels itself after 5 seconds. This stops a request that hangs forever.

The `try` and `catch` around the calls handles cancellation cleanly instead of crashing.

## What can go wrong in production

The most common bug is `async void`. It cannot be awaited, and its exceptions crash the process. Never use `async void` except for an event handler. Another bug is blocking on async code with `.Result` or `.Wait()`. That can deadlock the server. Always `await`. A third problem is starting too many parallel tasks. Ten calls in parallel is fine. Ten thousand is not. It can overload the database or the payment service. A fourth problem is forgetting the cancellation token. A request that never cancels can run forever and hold resources.

## How to debug it

If a request hangs, check where it waits. Add a log line before and after each `await`. If the "before" line prints and the "after" line never does, the call is stuck. Check the timeout and the cancellation token. If the code deadlocks, search for `.Result` or `.Wait()` on a task. Replace them with `await`. If the work is slow, check whether independent calls run one after another. If they do, run them together with `Task.WhenAll`, but only if they are truly independent. If an exception is lost, check for `async void` or a task that was started but never awaited.

## How a senior would review this in a PR

A senior checks that every I/O method is async and that the `async` keyword spreads all the way up to the caller. They look for `.Result`, `.Wait()`, and `async void` and reject them. They check that a `CancellationToken` is passed through, not dropped. They check that `Task.WhenAll` is used only for independent work, and that the code handles the case where one task fails. They also check that the code does not use `async` for pure CPU work, which adds cost with no gain.

## Common mistakes

1. Using `async void` instead of `async Task`.
2. Blocking with `.Result` or `.Wait()` instead of awaiting.
3. Starting a task and never awaiting it, so its exception is lost.
4. Forgetting to pass the `CancellationToken` to the inner calls.
5. Running dependent calls in parallel and reading a result that is not ready yet.
6. Making a CPU-only method async for no reason.
7. Catching a general `Exception` around an `await` and hiding a cancellation as a normal error.

---

← Previous: [LINQ and Collections](03-linq-collections.md) | [Next: Exceptions →](05-exceptions.md) | [↑ Level contents](../README.md)
