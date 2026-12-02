# 09 — Background Jobs: Retry and Dead-Letter Queue

## TL;DR

A failed job deserves three tries, not one — and after three, a place I can see, not silence. I retry with backoff, then I park it in a dead-letter queue.

## The problem I hit

My worker sent the email once. When the email server was down for 10 seconds, the order email never went out, and nobody knew. The log had one warning, buried under a thousand lines. A failed job that vanishes is worse than one that retries.

## How it works

### Retry with backoff

The worker in note 04 runs each job once. I replace `ProcessAsync` with a retry loop: three tries, waiting 2 seconds, then 4 seconds. On the third failure the job goes to the dead-letter queue.

```csharp
private async Task ProcessWithRetryAsync(EmailJob job, CancellationToken token)
{
    for (var attempt = 1; attempt <= 3; attempt++)
    {
        try
        {
            _logger.LogInformation("Email try {Attempt} for order {OrderId}", attempt, job.OrderId);

            // Demo: order 998 always fails, so I can watch it land in
            // the dead-letter queue after 3 tries.
            if (job.OrderId == 998)
            {
                throw new InvalidOperationException("Simulated permanent email failure for order 998.");
            }

            // Demo: order 999 fails on the first try, so I can watch the retry.
            if (job.OrderId == 999 && attempt == 1)
            {
                throw new InvalidOperationException("Simulated email failure for order 999.");
            }

            // I replace this line with a real email call.
            await Task.Delay(500, token);
            _logger.LogInformation("Email sent for order {OrderId}", job.OrderId);
            return;
        }
        catch (OperationCanceledException)
        {
            // Shutdown, not a failed email. I rethrow so the worker stops.
            throw;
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

    // Three tries are gone. The job goes to the dead-letter queue.
    await _deadLetters.AddAsync(new FailedJob(job, "Email failed after 3 tries", 3));
    _logger.LogError("Email failed for order {OrderId} after 3 tries", job.OrderId);
}
```

A retry only works if the job is safe to run twice. Idempotent means "safe to run twice": I check if the email was already sent.

> 💡 **Why this matters:** a retry fixes a slow email server, not a broken job. After 3 tries the job is broken, and the dead-letter queue is where I find it.

### Dead-letter queue

```csharp
// A failed job goes here, not into silence.
public sealed record FailedJob(EmailJob Job, string Reason, int Attempts);

public sealed class DeadLetterQueue
{
    // Unbounded on purpose: it holds only jobs that failed 3 times, so it grows slowly. I read it and clear it by hand.
    private readonly Channel<FailedJob> _channel =
        Channel.CreateUnbounded<FailedJob>();

    public async Task AddAsync(FailedJob job)
        => await _channel.Writer.WriteAsync(job);

    // I read the dead letters and clear them by hand: each read takes
    // one entry out, so what I read is what I still have to fix.
    public bool TryRead(out FailedJob? job) => _channel.Reader.TryRead(out job);
}
```

I register it like the job queue — `AddSingleton<DeadLetterQueue>()`. A poison job lands here after 3 tries, and the next good job still runs.

```csharp
// I add one field, and the worker takes the queue in its constructor.
private readonly DeadLetterQueue _deadLetters;

public EmailWorker(JobQueue queue, DeadLetterQueue deadLetters,
    ILogger<EmailWorker> logger)
{
    _queue = queue;
    _deadLetters = deadLetters;
    _logger = logger;
}
```

I read the dead letters through an endpoint — reading clears the queue, so what I read is what I still have to fix:

```csharp
// Admin only: read the dead-letter queue. Reading clears it: each entry
// is a job that failed 3 times, and each one is a bug I still have to fix.
app.MapGet("/admin/dead-letters", (DeadLetterQueue deadLetters) =>
{
    var found = new List<FailedJob>();
    while (deadLetters.TryRead(out var failed) && failed is not null)
    {
        found.Add(failed);
    }
    return Results.Ok(found);
}).RequireAuthorization("AdminOnly");
```

## What can go wrong

- A poison job always fails. I log the error and move on — one bad job never stops the others.
- A job that is not idempotent causes duplicates: I check if the email was already sent.
- A dead-letter queue nobody reads. I check it every day — each entry is a bug I have not fixed yet.
- A retry with no backoff hammers a sick server. I wait longer after each try.

> ⚠️ **Watch out:** I never retry forever: three tries with backoff, then the dead-letter queue. A job that retries forever blocks every job behind it.

## When to use it

| Situation | My choice |
|---|---|
| A slow email server, a short outage | Retry 3 times, wait 2s, then 4s |
| A job that always fails | Dead-letter queue, then I fix the cause |
| A job that sends money or email | Idempotent: safe to run twice |

## Try it

1. I post order 999 (it fails on try 1 only) and check it succeeds on try 2 after one retry, then the next good job still runs.
2. I post order 998 (it always fails) and check it lands in the dead-letter queue — I read it at `GET /admin/dead-letters`. Reading clears the queue, so I read it once and check the entry is there.
3. I shut the app down mid-retry and check that no fake failure is logged.

> 📌 **Remember:** a failed job should be loud: retried, then parked where I can see it.

## Exit checklist

- [ ] A failing job retries 3 times with backoff, then lands in the dead-letter queue.
- [ ] My job is safe to run twice and carries only an id.
- [ ] `OperationCanceledException` is rethrown, never swallowed as a failure.
- [ ] I check the dead-letter queue every day. Each entry is a bug.

---

← Previous: [Background Jobs](04-background-jobs.md) | [Next: File Upload →](05-file-upload.md) | [↑ Level contents](../README.md)

Task: [task4.md](../tasks/task4.md) | Example: [04-background-jobs.cs](../examples/04-background-jobs.cs)
