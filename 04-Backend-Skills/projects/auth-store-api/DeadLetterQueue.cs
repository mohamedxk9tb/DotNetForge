// DeadLetterQueue.cs - where failed jobs go after 3 tries, instead of silence.
// .NET 10, C# 14, nullable enabled.
// This is the pattern from note 09 in this level: a job that fails 3 times
// lands here with its reason, and I read it and clear it by hand.
// Unbounded on purpose: only jobs that failed 3 times land here, so it
// grows slowly. I never use it for money-critical work in production —
// for that I use a real queue with a dead-letter queue of its own.

using System.Threading.Channels;

// A failed job, with the reason it failed and how many tries it got.
public sealed record FailedJob(EmailJob Job, string Reason, int Attempts);

public sealed class DeadLetterQueue
{
    private readonly Channel<FailedJob> _channel =
        Channel.CreateUnbounded<FailedJob>();

    public async Task AddAsync(FailedJob job)
        => await _channel.Writer.WriteAsync(job);

    public int Count => _channel.Reader.Count;

    // I read the dead letters and clear them by hand: each read takes
    // one entry out, so what I read is what I still have to fix.
    public bool TryRead(out FailedJob? job) => _channel.Reader.TryRead(out job);
}
