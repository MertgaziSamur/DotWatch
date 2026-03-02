using DotWatch.Core.Abstractions;
using DotWatch.Core.Models;

namespace DotWatch.Core.Diagnostics;

/// <summary>
/// Detects async/await anti-patterns: ThreadPool starvation
/// and sync-over-async blocking scenarios.
/// </summary>
public sealed class AsyncDiagnosticAnalyzer : IDiagnosticDetector
{
    public string Name => "AsyncDiagnosticAnalyzer";

    private long _previousPendingWorkItems;
    private int _previousThreadCount;
    private int _starvationStreakCount;
    private readonly double _pendingRatioThreshold;
    private readonly int _starvationStreakThreshold;

    public AsyncDiagnosticAnalyzer(double pendingRatioThreshold = 0.8, int starvationStreakThreshold = 3)
    {
        _pendingRatioThreshold = pendingRatioThreshold;
        _starvationStreakThreshold = starvationStreakThreshold;
    }

    public Task<IReadOnlyList<DiagnosticEvent>> AnalyzeAsync(CancellationToken cancellationToken = default)
    {
        var events = new List<DiagnosticEvent>();

        ThreadPool.GetMaxThreads(out int maxWorker, out _);
        ThreadPool.GetAvailableThreads(out int availableWorker, out _);
        int activeWorker = maxWorker - availableWorker;
        int threadCount = ThreadPool.ThreadCount;
        long pendingWorkItems = ThreadPool.PendingWorkItemCount;

        // ThreadPool starvation: high utilization + high pending queue
        double utilization = maxWorker > 0 ? (double)activeWorker / maxWorker : 0;
        bool isStarving = utilization > _pendingRatioThreshold && pendingWorkItems > threadCount;

        if (isStarving)
        {
            _starvationStreakCount++;
        }
        else
        {
            _starvationStreakCount = 0;
        }

        if (_starvationStreakCount >= _starvationStreakThreshold)
        {
            events.Add(new DiagnosticEvent
            {
                DetectorName = Name,
                Message = $"ThreadPool starvation detected: {utilization:P0} utilization, {pendingWorkItems} pending items, streak={_starvationStreakCount}",
                Severity = DiagnosticSeverity.Critical,
                Details = new Dictionary<string, object>
                {
                    ["utilization_percent"] = Math.Round(utilization * 100, 2),
                    ["active_workers"] = activeWorker,
                    ["max_workers"] = maxWorker,
                    ["pending_work_items"] = pendingWorkItems,
                    ["thread_count"] = threadCount,
                    ["starvation_streak"] = _starvationStreakCount
                }
            });
        }
        else if (isStarving)
        {
            events.Add(new DiagnosticEvent
            {
                DetectorName = Name,
                Message = $"ThreadPool under pressure: {utilization:P0} utilization, {pendingWorkItems} pending items",
                Severity = DiagnosticSeverity.Warning,
                Details = new Dictionary<string, object>
                {
                    ["utilization_percent"] = Math.Round(utilization * 100, 2),
                    ["pending_work_items"] = pendingWorkItems,
                    ["thread_count"] = threadCount
                }
            });
        }

        // Sync-over-async detection: sudden thread count increase + pending spike
        if (_previousThreadCount > 0)
        {
            int threadDelta = threadCount - _previousThreadCount;
            long pendingDelta = pendingWorkItems - _previousPendingWorkItems;

            if (threadDelta > 10 && pendingDelta > 20)
            {
                events.Add(new DiagnosticEvent
                {
                    DetectorName = Name,
                    Message = $"Possible sync-over-async: thread count +{threadDelta}, pending items +{pendingDelta}",
                    Severity = DiagnosticSeverity.Warning,
                    Details = new Dictionary<string, object>
                    {
                        ["thread_delta"] = threadDelta,
                        ["pending_delta"] = pendingDelta,
                        ["current_threads"] = threadCount,
                        ["current_pending"] = pendingWorkItems
                    }
                });
            }
        }

        _previousPendingWorkItems = pendingWorkItems;
        _previousThreadCount = threadCount;

        return Task.FromResult<IReadOnlyList<DiagnosticEvent>>(events);
    }
}
