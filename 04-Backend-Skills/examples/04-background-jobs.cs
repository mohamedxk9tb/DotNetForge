// Example 04 - Background Jobs
// SNIPPET, not a runnable project: copy JobQueue and EmailWorker into
// a Minimal API project to run them.
// .NET 10, C# 14, nullable enabled.
// The API enqueues fast. The worker runs slow work in the background.
// In-memory queue: jobs are lost if the app restarts. Use Hangfire or a
// message queue for money-critical work in production.

using System.Threading.Channels;

// A small job. I keep it simple: only the order id.
// The worker loads the email from the saved order when it runs —
// the job never carries data that already lives on the order.
public sealed record EmailJob(int OrderId);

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
        _logger.LogInformation("Email worker started.");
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
                _logger.LogInformation("Email try {Attempt} for order {OrderId}", attempt, job.OrderId);

                // Demo failure: order 999 fails on the first try on
                // purpose, so I can watch the retry in the logs.
                if (job.OrderId == 999 && attempt == 1)
                {
                    throw new InvalidOperationException("Simulated email failure for order 999.");
                }

                // Replace this line with a real email call.
                await Task.Delay(500, token);
                _logger.LogInformation("Email sent for order {OrderId}", job.OrderId);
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
                _logger.LogWarning(ex, "Email failed for order {OrderId}, try {Attempt}",
                    job.OrderId, attempt);
                if (attempt < 3)
                {
                    await Task.Delay(TimeSpan.FromSeconds(2 * attempt), token);
                }
            }
        }

        _logger.LogError("Email failed for order {OrderId} after 3 tries", job.OrderId);
    }
}

public static class JobSetup
{
    // Call this from Program.cs: JobSetup.AddJobs(builder);
    public static void AddJobs(WebApplicationBuilder builder)
    {
        builder.Services.AddSingleton<JobQueue>();
        builder.Services.AddHostedService<EmailWorker>();
    }
}
