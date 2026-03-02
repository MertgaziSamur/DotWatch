using System.Diagnostics;
using DotWatch.Core.Abstractions;
using DotWatch.Core.Models;

namespace DotWatch.Core.Diagnostics;

/// <summary>
/// Detects thread count anomalies: sudden spikes and excessive total thread counts
/// which indicate thread pool exhaustion or runaway thread creation.
/// Does NOT use ProcessThread.WaitReason for blocked-ratio analysis because
/// WaitReason is too coarse to distinguish normal idle waits from real contention.
/// </summary>
public sealed class ThreadAnalyzer : IDiagnosticDetector
{
    public string Name => "ThreadAnalyzer";

    private int _previousThreadCount;
    private readonly int _threadCountSpikeThreshold;
    private readonly int _absoluteThreadCountWarning;
    private readonly int _absoluteThreadCountCritical;

    public ThreadAnalyzer(
        int threadCountSpikeThreshold = 50,
        int absoluteThreadCountWarning = 200,
        int absoluteThreadCountCritical = 500)
    {
        _threadCountSpikeThreshold = threadCountSpikeThreshold;
        _absoluteThreadCountWarning = absoluteThreadCountWarning;
        _absoluteThreadCountCritical = absoluteThreadCountCritical;
    }

    public Task<IReadOnlyList<DiagnosticEvent>> AnalyzeAsync(CancellationToken cancellationToken = default)
    {
        var events = new List<DiagnosticEvent>();
        var process = Process.GetCurrentProcess();
        int totalThreads = process.Threads.Count;

        // Detect thread count spike (sudden jump between checks)
        if (_previousThreadCount > 0)
        {
            int delta = totalThreads - _previousThreadCount;
            if (delta > _threadCountSpikeThreshold)
            {
                events.Add(new DiagnosticEvent
                {
                    DetectorName = Name,
                    Message = $"Thread count spike detected: {_previousThreadCount} -> {totalThreads} (+{delta})",
                    Severity = DiagnosticSeverity.Warning,
                    Details = new Dictionary<string, object>
                    {
                        ["previous_count"] = _previousThreadCount,
                        ["current_count"] = totalThreads,
                        ["delta"] = delta
                    }
                });
            }
        }

        // Detect excessive thread count (thread pool exhaustion / thread leak)
        if (totalThreads >= _absoluteThreadCountCritical)
        {
            events.Add(new DiagnosticEvent
            {
                DetectorName = Name,
                Message = $"Excessive thread count: {totalThreads} threads (critical threshold: {_absoluteThreadCountCritical})",
                Severity = DiagnosticSeverity.Critical,
                Details = new Dictionary<string, object>
                {
                    ["thread_count"] = totalThreads,
                    ["threshold"] = _absoluteThreadCountCritical
                }
            });
        }
        else if (totalThreads >= _absoluteThreadCountWarning)
        {
            events.Add(new DiagnosticEvent
            {
                DetectorName = Name,
                Message = $"High thread count: {totalThreads} threads (warning threshold: {_absoluteThreadCountWarning})",
                Severity = DiagnosticSeverity.Warning,
                Details = new Dictionary<string, object>
                {
                    ["thread_count"] = totalThreads,
                    ["threshold"] = _absoluteThreadCountWarning
                }
            });
        }

        _previousThreadCount = totalThreads;

        return Task.FromResult<IReadOnlyList<DiagnosticEvent>>(events);
    }
}
