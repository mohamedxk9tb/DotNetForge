# 04 — Background Jobs

## TL;DR

I do the fast work now and the slow work later, in the background. The user gets a fast answer, and the slow work runs safely.

## The problem I hit

A user placed an order. My API sent a confirmation email, updated the stock, and wrote a report, all inside the same request. The request took 12 seconds. The user saw a loading spinner, then a timeout — and the order was saved twice, because the user clicked "Buy" again. Slow work inside a request is a production problem.

## How it works

```csharp
using System.Threading.Channels;

// A small job. I keep it simple: an id and a type.
public sealed record EmailJob(int OrderId, string Email);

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

app.MapPost("/orders", async (Order order, JobQueue queue) =>
{
    // I save the order fast, then enqueue the slow email.
    await queue.EnqueueAsync(new EmailJob(order.Id, order.Email));
    return Results.Created($"/orders/{order.Id}", order);
});
```

`Channel<EmailJob>` is a safe queue: many requests can write to it, one worker reads from it, and I need no lock. `EnqueueAsync` is fast — the request never waits for the email. When the app shuts down, the token is cancelled, and the worker rethrows `OperationCanceledException` instead of logging a fake failure. Retries and the dead-letter queue live in note 09.

> 💡 **Why this matters:** the pattern is the same in every option — enqueue fast, process slow. I learn it once with `BackgroundService`, and it still fits when I move to Hangfire or a message queue.

## What can go wrong

- A restart loses in-memory jobs. If the app restarts after enqueue but before the email is sent, the email never goes out. I never use an in-memory queue for money-critical work — for that I use Hangfire or a queue that saves jobs first.
- A slow worker falls behind. I watch the queue size, add a second worker, or make the job faster.

> ⚠️ **Watch out:** I pass only an id in the job, never a huge object. The worker loads the data it needs when it runs.

## When to use it

| Situation | My choice |
|---|---|
| Learning, small jobs | `BackgroundService` + bounded `Channel<T>` |
| Jobs that must survive a restart | Hangfire — jobs live in a database, with retries and a dashboard |
| Many servers, heavy load | A message queue such as RabbitMQ |

## Try it

1. I create an order and time the response. It must return in well under 1 second, before the email finishes.
2. I check the logs: did the worker start? Did it read the job? A job with no logs is invisible.

> 📌 **Remember:** a request should be fast. Slow work goes to the background, with a queue and a log.

## Exit checklist

- [ ] My endpoint returns fast, before the slow work finishes.
- [ ] My queue is bounded, and my worker stops cleanly on shutdown.
- [ ] My job carries only an id, and one bad job never kills the worker.
- [ ] I read note 09 for the retry and dead-letter rules.

---

← Previous: [Caching: Invalidation and Stampedes](08-caching-invalidation.md) | [Next: Background Jobs: Retry and Dead-Letter Queue →](09-background-jobs-retry.md) | [↑ Level contents](../README.md)
