// DeadLetterQueue.cs - where failed jobs go after 3 tries, instead of silence.
// .NET 10, C# 14, nullable enabled.
// This is the pattern from note 09 in this level: a job that fails 3 times
// lands here with its reason, and I inspect it first, then acknowledge
// each entry by hand once I fixed its cause. Reading never clears it:
// GET /admin/dead-letters is a peek, and only an explicit acknowledge
// removes one entry, so a second look still shows what I have not fixed.
// Bounded at 1,000 entries (see MaxEntries below): only jobs that failed
// 3 times land here, so it grows slowly. I never use it for money-critical
// work in production — for that I use a real queue with a dead-letter
// queue of its own.

// A failed job, with the reason it failed and how many tries it got.
public sealed record FailedJob(EmailJob Job, string Reason, int Attempts);

public sealed class DeadLetterQueue
{
    // One list, guarded by a lock: the worker adds, the admin endpoint
    // peeks and acknowledges. A list (not a channel) is what makes a
    // non-destructive peek possible — a channel read always takes the
    // entry out. The list is bounded at 1,000 entries: past that I drop
    // the oldest entry, so a flood of poison jobs cannot grow memory
    // forever. Losing the oldest unacknowledged entry is the price of
    // that bound, and I log it when it happens.
    private const int MaxEntries = 1000;
    private readonly List<FailedJob> _entries = new();
    private readonly Lock _lock = new();
    private readonly ILogger<DeadLetterQueue> _logger;

    public DeadLetterQueue(ILogger<DeadLetterQueue> logger)
    {
        _logger = logger;
    }

    public Task AddAsync(FailedJob job)
    {
        lock (_lock)
        {
            if (_entries.Count >= MaxEntries)
            {
                var dropped = _entries[0];
                _entries.RemoveAt(0);
                _logger.LogWarning(
                    "Dead-letter queue is full. Dropping the oldest entry for order {OrderId}.",
                    dropped.Job.OrderId);
            }
            _entries.Add(job);
        }
        return Task.CompletedTask;
    }

    public int Count
    {
        get
        {
            lock (_lock)
            {
                return _entries.Count;
            }
        }
    }

    // Peek: a snapshot of every entry, without removing any of them.
    // I read this list to see what I still have to fix.
    public List<FailedJob> PeekAll()
    {
        lock (_lock)
        {
            return new List<FailedJob>(_entries);
        }
    }

    // Acknowledge one entry: remove the first entry for this order id.
    // Returns false when no entry for that order is waiting.
    public bool TryAcknowledge(int orderId)
    {
        lock (_lock)
        {
            var index = _entries.FindIndex(f => f.Job.OrderId == orderId);
            if (index < 0) return false;
            _entries.RemoveAt(index);
            return true;
        }
    }

    // I read the dead letters and clear them by hand: each read takes
    // one entry out. Kept for callers that drain the queue on purpose;
    // the admin endpoint does not use it — it peeks instead.
    public bool TryRead(out FailedJob? job)
    {
        lock (_lock)
        {
            if (_entries.Count == 0)
            {
                job = null;
                return false;
            }
            job = _entries[0];
            _entries.RemoveAt(0);
            return true;
        }
    }
}
