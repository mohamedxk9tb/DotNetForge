# 04 — Background Jobs

## TL;DR

I do the fast work now and the slow work later, in the background. The user gets a fast answer, and the slow work runs safely.

## The problem I hit

A user placed an order. My API sent a confirmation email, updated the stock, and wrote a report, all inside the same request. The request took 12 seconds. The user saw a loading spinner, then a timeout — and the order was saved twice, because the user clicked "Buy" again. Slow work inside a request is a production problem.

## How it works

Two new pieces. A `Channel<T>` is a safe queue between the request and the worker: many requests can write to it, one worker reads from it, and I need no lock. A `BackgroundService` is a loop that runs with the app: it starts when the app starts, reads jobs one at a time, and stops cleanly when the app shuts down.

The flow, in one line:

```text
POST /orders → I save the order → EnqueueAsync → Channel (100 jobs max) → EmailWorker → email sent
```

```csharp
using System.Threading.Channels;

// A small job. I keep it simple: only the order id.
// The worker loads the email from the saved order when it runs.
public sealed record EmailJob(int OrderId);

public sealed class JobQueue
{
    // Bounded, not unbounded: the queue holds 100 jobs at most.
    // An unbounded queue grows forever when the worker falls behind.
    // When the queue is full, the writer waits.
    private readonly Channel<EmailJob> _channel =
        Channel.CreateBounded<EmailJob>(new BoundedChannelOptions(100)
        {
            FullMode = BoundedChannelFullMode.Wait
        });

    public async Task EnqueueAsync(EmailJob job)
    {
        await _channel.Writer.WriteAsync(job);
    }

    public async Task<EmailJob> DequeueAsync(CancellationToken token)
    {
        return await _channel.Reader.ReadAsync(token);
    }
}

public sealed class EmailWorker : BackgroundService
{
    private readonly JobQueue _queue;
    private readonly ILogger<EmailWorker> _logger;

    public EmailWorker(JobQueue queue, ILogger<EmailWorker> logger)
    {
        _queue = queue;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Email worker started.");
        while (!stoppingToken.IsCancellationRequested)
        {
            var job = await _queue.DequeueAsync(stoppingToken);
            await ProcessAsync(job, stoppingToken);
        }
    }

    private async Task ProcessAsync(EmailJob job, CancellationToken token)
    {
        try
        {
            // I replace this line with a real email call.
            await Task.Delay(500, token);
            _logger.LogInformation("Email sent for order {OrderId}", job.OrderId);
        }
        catch (OperationCanceledException)
        {
            // Shutdown, not a failed email. I rethrow so the
            // worker stops instead of logging a fake failure.
            throw;
        }
        catch (Exception ex)
        {
            // One bad job must never kill the worker. I log it
            // and move on. Retries live in note 09.
            _logger.LogWarning(ex, "Email failed for order {OrderId}", job.OrderId);
        }
    }
}
```

```csharp
// Register and use it:
builder.Services.AddSingleton<JobQueue>();
builder.Services.AddHostedService<EmailWorker>();

// The order store from note 02: a dictionary keyed by id.
var orders = new ConcurrentDictionary<int, Order>();

app.MapPost("/orders", async (Order order, JobQueue queue) =>
{
    // I save the order first, then enqueue the slow email.
    // A job must be saved before the API returns 201: a restart
    // after enqueue but before the save loses the order, and the
    // worker would send an email for an order that does not exist.
    orders[order.Id] = order;
    await queue.EnqueueAsync(new EmailJob(order.Id));
    return Results.Created($"/orders/{order.Id}", order);
});
```

When the app shuts down, the token is cancelled, and the worker rethrows `OperationCanceledException` instead of logging a fake failure. `EnqueueAsync` is fast — the request never waits for the email, unless the queue is full: a full queue makes the writer wait (backpressure by design), so a stuck worker slows new orders instead of growing memory forever. Retries and the dead-letter queue live in note 09.

> 💡 **Why this matters:** the pattern is the same in every option — enqueue fast, process slow. I learn it once with `BackgroundService`, and it still fits when I move to Hangfire or a message queue.

## What can go wrong

- A restart loses in-memory jobs. If the app restarts after enqueue but before the email is sent, the email never goes out. I never use an in-memory queue for money-critical work — for that I use Hangfire or a queue that saves jobs first.
- A durable queue alone is not enough: my orders live in memory too, so a restart loses the order even if the queue survives — durability is a property of the whole store, not just the queue.
- A double-submit still creates two orders: backgrounding only makes it faster. I fix it with an idempotency key: the client sends one unique key per buy (an `Idempotency-Key` header), I store it with the order, and a second create with the same key returns the first order instead of a second one.
- A slow worker falls behind. I watch the queue size — I log each enqueue, and `_channel.Reader.Count` tells me how many jobs wait — then I add a second worker, or make the job faster.

> ⚠️ **Watch out:** I pass only an id in the job, never a huge object. The worker loads the data it needs when it runs.

## When to use it

| Situation | My choice |
|---|---|
| Learning, small jobs | `BackgroundService` + bounded `Channel<T>` |
| Jobs that must survive a restart | Hangfire — jobs live in a database, with retries and a dashboard |
| Many servers, heavy load | A message queue such as RabbitMQ |

## Try it

1. I create an order. It must return before the email finishes: the response comes first, the email log appears after it.
2. I check the logs: did the worker start? Did it read the job? A job with no logs is invisible.

> 📌 **Remember:** a request should be fast. Slow work goes to the background, with a queue and a log.

## Exit checklist

- [ ] My endpoint returns fast, before the slow work finishes.
- [ ] My queue is bounded, and my worker stops cleanly on shutdown.
- [ ] My job carries only an id, and one bad job never kills the worker.
- [ ] I read note 09 for the retry and dead-letter rules.

---

← Previous: [Caching: Invalidation and Stampedes](08-caching-invalidation.md) | [Next: Background Jobs: Retry and Dead-Letter Queue →](09-background-jobs-retry.md) | [↑ Level contents](../README.md)

Task: [task4.md](../tasks/task4.md) | Example: [04-background-jobs.cs](../examples/04-background-jobs.cs)
