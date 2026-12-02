# 04 — Background Jobs

## TL;DR

I do the fast work now and the slow work later, in the background. The user gets a fast answer, and the slow work runs safely, with retries.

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
    // An unbounded queue grows forever when the worker falls behind,
    // until the app runs out of memory. When the queue is full, the
    // writer waits instead of piling up work I cannot finish.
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
        while (!stoppingToken.IsCancellationRequested)
        {
            var job = await _queue.DequeueAsync(stoppingToken);
            await ProcessWithRetryAsync(job, stoppingToken);
        }
    }

    private async Task ProcessWithRetryAsync(EmailJob job, CancellationToken token)
    {
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            try
            {
                // I replace this line with a real email call.
                await Task.Delay(500, token);
                _logger.LogInformation("Email sent for order {OrderId}", job.OrderId);
                return;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Email failed for order {OrderId}, try {Attempt}", job.OrderId, attempt);
                if (attempt < 3)
                {
                    await Task.Delay(TimeSpan.FromSeconds(2 * attempt), token);
                }
            }
        }

        _logger.LogError("Email failed for order {OrderId} after 3 tries", job.OrderId);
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

`Channel<EmailJob>` is a safe queue: many requests can write to it, one worker reads from it, and I need no lock. `EnqueueAsync` is fast — the request never waits for the email. The worker tries three times, waiting 2 seconds, then 4 seconds. On the third failure there is no more waiting: the method logs the error and returns, and the worker moves on to the next job. I never let one bad job kill the worker.

💡 **Why this matters:** the pattern is the same in every option — enqueue fast, process slow, retry on failure. I learn it once with `BackgroundService`, and it still fits when I move to Hangfire or a message queue.

## What can go wrong

- A restart loses in-memory jobs. If the app restarts after enqueue but before the email is sent, the email never goes out. I never use an in-memory queue for money-critical work — for that I use Hangfire or a queue that saves jobs first.
- A poison job always fails. My code logs the error and moves to the next job. I never let one bad job stop all other jobs.
- A job that is not idempotent causes duplicates. Idempotent means "safe to run twice". I check if the email was already sent before I send it again.
- A slow worker falls behind. I watch the queue size, add a second worker, or make the job faster.

⚠️ **Watch out:** I pass only an id in the job, never a huge object. The worker loads the data it needs when it runs.

## When to use it

| Situation | My choice |
|---|---|
| Learning, small jobs | `BackgroundService` + bounded `Channel<T>` |
| Jobs that must survive a restart | Hangfire — jobs live in a database, with retries and a dashboard |
| Many servers, heavy load | A message queue such as RabbitMQ |

## Try it

1. I create an order and time the response. It must return in well under 1 second, before the email finishes.
2. I make one job fail on the first try (for example, order id 999) and check that it retries three times, then logs an error — and that the next good job still runs.
3. I check the logs: did the worker start? Did it read the job? A job with no logs is invisible.

📌 **Remember:** a request should be fast. Slow work goes to the background, with a queue, a retry, and a log.

## Exit checklist

- [ ] My endpoint returns fast, before the slow work finishes.
- [ ] My queue is bounded, and my worker stops cleanly on shutdown.
- [ ] A failing job retries 3 times, then logs an error and moves on.
- [ ] My job is safe to run twice, and it carries only an id.

---

← Previous: [Caching with Redis](03-caching-redis.md) | [Next: File Upload →](05-file-upload.md) | [↑ Level contents](../README.md)
