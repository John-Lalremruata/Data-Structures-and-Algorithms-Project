namespace DsaOptimization.Scheduling;

public sealed record ScheduledTask(
    string TaskId,
    string Name,
    int Priority,       // Lower number = higher priority (1 = Critical, 5 = Low)
    DateTime DueUtc,
    Func<CancellationToken, Task> Action);

/// <summary>
/// Optimized Task Scheduler backed by a binary min-heap PriorityQueue.
/// - Enqueue: O(log n) instead of O(n log n) list re-sorting on every insertion.
/// - Dequeue: O(log n) with deterministic tie-breaking by Priority -> DueUtc -> FIFO Sequence.
/// </summary>
public class OptimizedTaskScheduler
{
    private readonly PriorityQueue<ScheduledTask, (int Priority, DateTime DueUtc, long Sequence)> _queue = new();
    private long _sequenceCounter;

    public int PendingCount => _queue.Count;

    public void Enqueue(ScheduledTask task)
    {
        if (task is null) throw new ArgumentNullException(nameof(task));
        if (string.IsNullOrWhiteSpace(task.TaskId)) throw new ArgumentException("TaskId is required.", nameof(task));
        if (task.Priority < 1 || task.Priority > 5)
        {
            throw new ArgumentOutOfRangeException(nameof(task), "Priority must be between 1 (Critical) and 5 (Low).");
        }

        long seq = Interlocked.Increment(ref _sequenceCounter);
        _queue.Enqueue(task, (task.Priority, task.DueUtc, seq));
    }

    public bool TryDequeueNext(out ScheduledTask? nextTask) =>
        _queue.TryDequeue(out nextTask, out _);

    public IReadOnlyList<ScheduledTask> DrainInExecutionOrder()
    {
        var ordered = new List<ScheduledTask>(_queue.Count);
        while (_queue.TryDequeue(out var task, out _))
        {
            ordered.Add(task);
        }

        return ordered;
    }
}
