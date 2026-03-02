using DotWatch.Core.Abstractions;
using DotWatch.Core.Models;

namespace DotWatch.Core.Diagnostics;

public sealed class ContentionMonitor : IDiagnosticDetector, IDisposable
{
    public string Name => "ContentionMonitor";

    private readonly ContentionEventListener _eventListener;
    private readonly TimeSpan _highContentionThreshold;

    public ContentionMonitor(TimeSpan? highContentionThreshold = null)
    {
        _highContentionThreshold = highContentionThreshold ?? TimeSpan.FromMilliseconds(100);
        _eventListener = new ContentionEventListener();
    }

    public Task<IReadOnlyList<DiagnosticEvent>> AnalyzeAsync(CancellationToken cancellationToken = default)
    {
        var events = new List<DiagnosticEvent>();
        var snapshot = _eventListener.TakeSnapshot();

        if (snapshot.TotalContentionCount > 0)
        {
            events.Add(new DiagnosticEvent
            {
                DetectorName = Name,
                Message = $"Thread contention detected: {snapshot.TotalContentionCount} contention(s) since last check, total duration {snapshot.TotalContentionDurationMs:F2}ms",
                Severity = snapshot.MaxContentionDurationMs > _highContentionThreshold.TotalMilliseconds
                    ? DiagnosticSeverity.Warning
                    : DiagnosticSeverity.Info,
                Details = new Dictionary<string, object>
                {
                    ["total_contention_count"] = snapshot.TotalContentionCount,
                    ["total_contention_duration_ms"] = snapshot.TotalContentionDurationMs,
                    ["max_contention_duration_ms"] = snapshot.MaxContentionDurationMs,
                    ["avg_contention_duration_ms"] = snapshot.TotalContentionCount > 0
                        ? snapshot.TotalContentionDurationMs / snapshot.TotalContentionCount
                        : 0
                }
            });
        }

        if (snapshot.MaxContentionDurationMs > _highContentionThreshold.TotalMilliseconds * 5)
        {
            events.Add(new DiagnosticEvent
            {
                DetectorName = Name,
                Message = $"Potential race condition risk: very high lock contention detected ({snapshot.MaxContentionDurationMs:F2}ms)",
                Severity = DiagnosticSeverity.Critical,
                Details = new Dictionary<string, object>
                {
                    ["max_contention_duration_ms"] = snapshot.MaxContentionDurationMs
                }
            });
        }

        return Task.FromResult<IReadOnlyList<DiagnosticEvent>>(events);
    }

    public void Dispose() => _eventListener.Dispose();
}
