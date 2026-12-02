// JobQueue.cs - the in-memory queue for order emails in auth-store-api.
// .NET 10, C# 14, nullable enabled.
// The API enqueues fast. EmailWorker runs the slow email work in the
// background. This is the pattern from note 04 in this level.
// In-memory queue: jobs are lost if the app restarts. I never use it
// for money-critical work in production — for that I use Hangfire or
// a message queue that saves jobs first.

using System.Threading.Channels;

// A small job. I keep it simple: only the order id.
// The worker loads the email from the saved order when it runs,
// so the job never carries data that already lives on the order.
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
