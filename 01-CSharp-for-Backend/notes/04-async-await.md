# 04 — Async and Await

## TL;DR

I make I/O async so a waiting request frees its thread for another request. I `await` everything, I pass the `CancellationToken` through, and I only run calls in parallel when they do not depend on each other.

## The problem I hit

My API called a payment service, and the call took 2 seconds. While it waited, the thread that handled the request did nothing. It just sat and waited. With 100 users paying at the same time, 100 threads sat and waited, my server ran out of threads, new requests queued up, and the site stopped answering. The CPU was almost idle. The problem was not the CPU. The problem was that threads were blocked waiting for the network. A backend spends most of its time waiting: for a database, for an API, for a file.

> 💡 **Why this matters:** I do not make code async to make it faster for one user. I make it async so the server can serve many users at once.

## How it works

```csharp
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

// The two calls below are fake and independent: ChargeAsync does not
// need the loaded order, so I start both and wait for both. In a real
// checkout the charge depends on the loaded order, so I would await the
// load first and only charge after it succeeds.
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

static async Task<string> LoadOrderAsync(int orderId, CancellationToken token)
{
    await Task.Delay(300, token);
    return $"Order {orderId}";
}

static async Task<bool> ChargeAsync(int orderId, CancellationToken token)
{
    await Task.Delay(500, token);
    Console.WriteLine($"Charged order {orderId}");
    return true;
}
```

```mermaid
flowchart LR
    A[t = 0: start Load 300ms + Charge 500ms] --> B[t = 300ms: Load done]
    B --> C[t = 500ms: Charge done, WhenAll returns]
    C --> D[Total about 500ms, not 800ms]
```

Read the diagram: both calls start at t = 0, the 300 ms load finishes first, and `Task.WhenAll` returns when the 500 ms charge finishes — about 500 ms in total, not 800 ms. The two numbers to hold on to are 500 ms in parallel and 800 ms one after the other.

`await Task.Delay(500, token)` pauses this method without blocking the thread. The thread goes back to the pool and can serve another request. `Task.WhenAll` waits until both tasks finish. The token cancels the work after 5 seconds, so a hanging request cannot run forever. In short: `try` runs the risky code, and `catch` runs only when that code throws — the type in parentheses picks which failures it handles. (The `try`/`catch` shape here is the same one note 05 explains in full.)

> ⚠️ **Watch out:** `.Result` and `.Wait()` block a thread-pool thread while it waits for the work to finish. Under load the pool runs out of free threads, new requests queue up, and the server stops answering — thread-pool starvation, not a deadlock (ASP.NET Core has no sync context to deadlock on). I always `await`. I also never use `async void` — it cannot be awaited, and its exceptions crash the process.

## What can go wrong

I start too many parallel tasks. Ten calls in parallel is fine. Ten thousand is not: I overload the database or the payment service. I forget the cancellation token, and a request that never cancels runs forever and holds resources. I start a task and never await it, so its exception is lost. I make a CPU-only method async for no reason, which adds cost with no gain.

> 📌 **Remember:** `async` spreads all the way up to the caller. If I await inside a method, the method is async, and its caller awaits it too.

## When to use it

| Case | What I use |
| --- | --- |
| Database, HTTP, or file I/O | `async` / `await`, token passed through |
| Two calls that do not depend on each other | Start both, then `await Task.WhenAll` |
| A call that depends on another call's result | `await` the first call, then start the second |
| Pure CPU work | Sync code — `async` adds nothing here |
| A task that may hang | A `CancellationToken` with a timeout |

## Try it

1. Copy the code above into a new console project and run it.
2. Time the parallel version against a version that awaits one call, then the other.
3. Change the timeout to 100 ms and watch the outer catch report the cancellation cleanly.

## Exit checklist

- [ ] Every I/O method is async, all the way up to the caller.
- [ ] No `.Result`, no `.Wait()`, no `async void` anywhere.
- [ ] The `CancellationToken` reaches every inner call.
- [ ] `Task.WhenAll` is used only for calls that do not depend on each other, and a failure of one call is handled, not ignored.

---

← Previous: [LINQ and Collections](03-linq-collections.md) | [Next: Exceptions →](05-exceptions.md) | [↑ Level contents](../README.md)

Task: [task4.md](../tasks/task4.md) | Example: [04-async-await.cs](../examples/04-async-await.cs)
