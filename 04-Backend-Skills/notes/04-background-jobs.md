# 04 — Background Jobs

## The real problem

A user placed an order. The API sent a confirmation email, updated the stock, and wrote a report, all inside the same request. The request took 12 seconds. The user saw a loading spinner, then a timeout. The order was saved twice, because the user clicked "Buy" again.

Slow work inside a request is a production problem. If email or file work fails, the user request fails too, even though the order itself was fine.

The fix is simple: do the fast work now, and do the slow work later, in the background. The user gets a fast answer. The slow work runs safely, with retries.

## Options

**Option A: `IHostedService` and `BackgroundService`.** Built into .NET. Good for a simple queue that runs inside your app. No extra server. The limit: if the app restarts, queued work in memory is lost. Good for learning and for small jobs.

**Option B: Hangfire.** A popular library. It stores jobs in a database, shows a dashboard, and retries failed jobs. It is strong and proven. The cost: one more library, one more database table, and more setup.

**Option C: A message queue, such as RabbitMQ.** The API sends a message. A worker reads it and does the work. This scales well and survives restarts. The cost: one more server to run and monitor. Too much for a first project.

## Trade-offs

`BackgroundService` is free and simple, but jobs in memory can be lost. Hangfire is safe and has retries, but it needs setup. A queue is the most robust, but it is the most work.

For a real store with money on the line, use Hangfire or a queue, so a restart does not lose an order email.

## My decision and why

Use `BackgroundService` with a `Channel<T>` queue in this level. The API adds a job and returns at once. The worker reads jobs one by one.

Why? The pattern is the same in all three options: enqueue fast, process slow, retry on failure.

Also add a retry rule: try three times, with a short wait between tries. Log every failure. Never lose a job silently.

## Code

```csharp
using System.Threading.Channels;

// A small job. Keep it simple: an id and a type.
public sealed record EmailJob(int OrderId, string Email);

public sealed class JobQueue
{
    private readonly Channel<EmailJob> _channel =
        Channel.CreateUnbounded<EmailJob>();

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
                // Replace this line with a real email call.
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

Register and use it:

```csharp
builder.Services.AddSingleton<JobQueue>();
builder.Services.AddHostedService<EmailWorker>();

app.MapPost("/orders", async (Order order, JobQueue queue) =>
{
    // Save the order fast, then enqueue the slow email.
    await queue.EnqueueAsync(new EmailJob(order.Id, order.Email));
    return Results.Created($"/orders/{order.Id}", order);
});
```

## Line-by-line walkthrough

`Channel<EmailJob>` is a safe queue. Many requests can write to it. One worker reads from it. You do not need a lock.

`CreateUnbounded` means the queue has no size limit. That is fine for learning. In production, use a bounded channel.

`EnqueueAsync` is fast. It only adds the job to the queue. The request does not wait for the email. That is the whole point.

`BackgroundService` runs `ExecuteAsync` when the app starts. The loop reads jobs until the app stops.

`ProcessWithRetryAsync` tries three times. After each failure, it waits longer: 2 seconds, then 4 seconds.

The `catch` has no filter, so it catches the third failure too. On the third failure there is no more waiting — the method logs the error and returns, and the worker moves on to the next job. I never let one bad job kill the worker: without this, the third failure would escape `ProcessWithRetryAsync`, crash `ExecuteAsync`, and stop every job behind it.

The final log after three failures is important. The job is not lost silently.

## What can go wrong in production

A restart loses in-memory jobs. If the app restarts after enqueue but before the email is sent, the email never goes out. Do not use an in-memory queue for money-critical work.

A poison job always fails. Our code logs the error and moves to the next job. Never let one bad job stop all other jobs.

A slow worker can fall behind. Watch the queue size. Add a second worker, or make the job faster.

A job that is not idempotent causes duplicates. Idempotent means "safe to run twice". Check if the email was already sent before you send it again.

## How to debug it

First, check the logs. Did the worker start? Did it read the job? A job with no logs is invisible.

Test with a slow job. Enqueue a job, then check that the HTTP response returns fast, before the job finishes. If the response is slow, the job is still running inside the request.

Test a failing job. Check that it retries three times, then logs an error, and that the next good job still runs.

## How I review this in a PR

I would ask: what happens on restart? Is this job safe to run twice? What happens after three failures? Who gets alerted? Is the queue bounded? Is there a log for every step?

I would check that no slow work is left inside the request handler, and that the job carries only an id, not a huge object.

I would reject a PR that does email, file, or report work inside a user request with no timeout, or a PR that swallows exceptions with an empty `catch`.

## Common mistakes

- Using `Task.Run` with no queue and no retry. If the app restarts, the work is gone.
- Swallowing exceptions in the worker. A silent failure is the worst failure.
- Letting one bad job block the whole queue.
- Putting a huge object in the job. Pass an id, and load data in the worker.
- No retry limit. An infinite retry loop will use all CPU and fill the logs.
- No idempotency check. A retry can send the same email twice.

A request should be fast. Slow work goes to the background, with a queue, a retry, and a log.

---

← Previous: [Caching with Redis](03-caching-redis.md) | [Next: File Upload →](05-file-upload.md) | [↑ Level contents](../README.md)
