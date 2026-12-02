// EmailWorker.cs - the background worker for order emails in auth-store-api.
// .NET 10, C# 14, nullable enabled.
// It reads EmailJob values from JobQueue, one at a time, and sends each
// confirmation email with up to 3 tries. After the third failure the job
// lands in DeadLetterQueue instead of vanishing. This is the pattern from
// notes 04 and 09 in this level, running for real: POST /orders enqueues,
// this worker sends. In-memory queue: jobs are lost if the app restarts.
// I never use it for money-critical work in production — for that I use
// Hangfire or a message queue that saves jobs first.

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;

public sealed class EmailWorker : BackgroundService
{
    private readonly JobQueue _queue;
    private readonly DeadLetterQueue _deadLetters;
    private readonly ILogger<EmailWorker> _logger;
    private readonly ConcurrentDictionary<int, Order> _orders;

    public EmailWorker(JobQueue queue, DeadLetterQueue deadLetters,
        ILogger<EmailWorker> logger, ConcurrentDictionary<int, Order> orders)
    {
        _queue = queue;
        _deadLetters = deadLetters;
        _logger = logger;
        _orders = orders;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Email worker started.");
        while (!stoppingToken.IsCancellationRequested)
        {
            var job = await _queue.DequeueAsync(stoppingToken);
            await ProcessWithRetryAsync(job, stoppingToken);
        }
    }

    private async Task ProcessWithRetryAsync(EmailJob job, CancellationToken token)
    {
        // The job carries only the order id, so I load the email from
        // the saved order — the same rule note 04 teaches. If the order
        // is gone, there is nobody to email, so I stop without retrying.
        if (!_orders.TryGetValue(job.OrderId, out var order))
        {
            _logger.LogError("Order {OrderId} no longer exists; I skip its email.", job.OrderId);
            return;
        }

        for (var attempt = 1; attempt <= 3; attempt++)
        {
            try
            {
                _logger.LogInformation("Email try {Attempt} for order {OrderId}", attempt, job.OrderId);

                // Demo failure: order 999 fails on the first try on
                // purpose, so I can watch the retry in the logs.
                // Send an order with id 999 to see it: the worker logs
                // the failure, waits 2 seconds, then sends it on try 2.
                // Order 998 always fails, so I can watch a job land in
                // the dead-letter queue after 3 tries.
                if (job.OrderId == 998)
                {
                    throw new InvalidOperationException("Simulated permanent email failure for order 998.");
                }
                if (job.OrderId == 999 && attempt == 1)
                {
                    throw new InvalidOperationException("Simulated email failure for order 999.");
                }

                // I replace this line with a real email call.
                await Task.Delay(500, token);
                _logger.LogInformation("Email sent to {Email} for order {OrderId}", order.Email, job.OrderId);
                return;
            }
            catch (OperationCanceledException)
            {
                // Shutdown, not a failed email. I never swallow this:
                // I rethrow so the worker stops instead of logging a
                // fake retry and waiting out a retry delay.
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
}
