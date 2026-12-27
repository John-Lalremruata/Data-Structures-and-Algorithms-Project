using System.Diagnostics;
using DsaOptimization.Scheduling;
using Microsoft.Extensions.Logging;

namespace DsaOptimization.Execution;

public sealed record TaskExecutionReport(
    int TotalTasks,
    int Succeeded,
    int Failed,
    TimeSpan TotalDuration,
    IReadOnlyList<string> Errors);

/// <summary>
/// Debugged and Hardened Task Execution Engine.
/// Fixes implemented with Microsoft Copilot:
/// 1. Validates null tasks and null action delegates before execution.
/// 2. Enforces per-task execution timeouts using linked CancellationTokenSource.
/// 3. Adds bounded retry logic for transient failures.
/// 4. Isolates exceptions per task so one faulty task never halts the remaining queue.
/// 5. Logs lifecycle events, timings, and errors via structured ILogger.
/// </summary>
public class ResilientTaskExecutor
{
    private readonly ILogger<ResilientTaskExecutor> _logger;
    private readonly TimeSpan _perTaskTimeout;
    private readonly int _maxRetries;

    public ResilientTaskExecutor(
        ILogger<ResilientTaskExecutor> logger,
        TimeSpan? perTaskTimeout = null,
        int maxRetries = 2)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _perTaskTimeout = perTaskTimeout ?? TimeSpan.FromSeconds(10);
        _maxRetries = Math.Clamp(maxRetries, 0, 5);
    }

    public async Task<TaskExecutionReport> ExecuteAllAsync(
        OptimizedTaskScheduler scheduler,
        CancellationToken cancellationToken = default)
    {
        if (scheduler is null) throw new ArgumentNullException(nameof(scheduler));

        var overallStopwatch = Stopwatch.StartNew();
        int total = 0;
        int succeeded = 0;
        int failed = 0;
        var errors = new List<string>();

        while (scheduler.TryDequeueNext(out var task))
        {
            if (cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning("Task execution stopped early due to external cancellation.");
                break;
            }

            if (task is null || task.Action is null)
            {
                _logger.LogWarning("Skipped invalid or null task entry in queue.");
                continue;
            }

            total++;
            bool completed = await ExecuteWithRetryAsync(task, errors, cancellationToken);
            if (completed) succeeded++;
            else failed++;
        }

        overallStopwatch.Stop();
        _logger.LogInformation(
            "Batch completed: {Succeeded}/{Total} succeeded, {Failed} failed in {ElapsedMs} ms.",
            succeeded, total, failed, overallStopwatch.ElapsedMilliseconds);

        return new TaskExecutionReport(total, succeeded, failed, overallStopwatch.Elapsed, errors);
    }

    private async Task<bool> ExecuteWithRetryAsync(
        ScheduledTask task,
        List<string> errors,
        CancellationToken outerToken)
    {
        for (int attempt = 1; attempt <= _maxRetries + 1; attempt++)
        {
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(outerToken);
            timeoutCts.CancelAfter(_perTaskTimeout);

            var sw = Stopwatch.StartNew();
            try
            {
                _logger.LogInformation(
                    "Starting Task {TaskId} ('{Name}', Priority {Priority}) — Attempt {Attempt}.",
                    task.TaskId, task.Name, task.Priority, attempt);

                await task.Action(timeoutCts.Token);

                sw.Stop();
                _logger.LogInformation(
                    "Task {TaskId} completed in {ElapsedMs} ms.",
                    task.TaskId, sw.ElapsedMilliseconds);
                return true;
            }
            catch (OperationCanceledException) when (!outerToken.IsCancellationRequested)
            {
                sw.Stop();
                string msg = $"Task {task.TaskId} timed out after {_perTaskTimeout.TotalSeconds:F1}s (Attempt {attempt}).";
                _logger.LogWarning(msg);
                if (attempt > _maxRetries)
                {
                    errors.Add(msg);
                    return false;
                }
            }
            catch (Exception ex)
            {
                sw.Stop();
                string msg = $"Task {task.TaskId} failed on attempt {attempt}: {ex.Message}";
                _logger.LogError(ex, "Error executing Task {TaskId} on attempt {Attempt}.", task.TaskId, attempt);

                if (attempt > _maxRetries)
                {
                    errors.Add(msg);
                    return false;
                }

                // Brief backoff before retrying transient error
                await Task.Delay(TimeSpan.FromMilliseconds(150 * attempt), outerToken);
            }
        }

        return false;
    }
}
