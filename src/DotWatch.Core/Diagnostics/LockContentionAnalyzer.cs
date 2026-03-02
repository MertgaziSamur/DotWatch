using System.Collections.Concurrent;
using System.Diagnostics.Tracing;
using DotWatch.Core.Abstractions;
using DotWatch.Core.Models;

namespace DotWatch.Core.Diagnostics;

/// <summary>
/// Advanced lock contention analyzer that tracks hotspots, convoy patterns,
/// and computes duration percentiles (p50, p95, p99).
/// </summary>
public sealed class LockContentionAnalyzer : IDiagnosticDetector, IDisposable
{
    public string Name => "LockContentionAnalyzer";

    private readonly LockContentionEventListener _listener;
    private readonly int _convoyThreshold;

    public LockContentionAnalyzer(int convoyThreshold = 5)
    {
        _convoyThreshold = convoyThreshold;
        _listener = new LockContentionEventListener();
    }

    public Task<IReadOnlyList<DiagnosticEvent>> AnalyzeAsync(CancellationToken cancellationToken = default)
    {
        var events = new List<DiagnosticEvent>();
        var snapshot = _listener.TakeSnapshot();

        if (snapshot.Durations.Count == 0)
            return Task.FromResult<IReadOnlyList<DiagnosticEvent>>(events);

        var sorted = snapshot.Durations.OrderBy(d => d).ToList();
        double p50 = Percentile(sorted, 0.50);
        double p95 = Percentile(sorted, 0.95);
        double p99 = Percentile(sorted, 0.99);

        events.Add(new DiagnosticEvent
        {
            DetectorName = Name,
            Message = $"Lock contention: {sorted.Count} events, p50={p50:F2}ms, p95={p95:F2}ms, p99={p99:F2}ms",
            Severity = p99 > 500 ? DiagnosticSeverity.Critical
                : p95 > 100 ? DiagnosticSeverity.Warning
                : DiagnosticSeverity.Info,
            Details = new Dictionary<string, object>
            {
                ["contention_count"] = sorted.Count,
                ["p50_ms"] = Math.Round(p50, 2),
                ["p95_ms"] = Math.Round(p95, 2),
                ["p99_ms"] = Math.Round(p99, 2)
            }
        });

        // Hotspot detection: threads with most contention
        var hotspots = snapshot.ThreadContentionCounts
            .OrderByDescending(kv => kv.Value)
            .Take(3)
            .Where(kv => kv.Value >= 3)
            .ToList();

        if (hotspots.Count > 0)
        {
            events.Add(new DiagnosticEvent
            {
                DetectorName = Name,
                Message = $"Lock contention hotspots: {string.Join(", ", hotspots.Select(h => $"Thread {h.Key}={h.Value} contentions"))}",
                Severity = DiagnosticSeverity.Warning,
                Details = new Dictionary<string, object>
                {
                    ["hotspot_threads"] = string.Join(", ", hotspots.Select(h => $"{h.Key}:{h.Value}"))
                }
            });
        }

        // Convoy detection: many threads contending in a short window
        if (snapshot.ConcurrentContentionPeak >= _convoyThreshold)
        {
            events.Add(new DiagnosticEvent
            {
                DetectorName = Name,
                Message = $"Lock convoy detected: {snapshot.ConcurrentContentionPeak} threads contending simultaneously (threshold: {_convoyThreshold})",
                Severity = DiagnosticSeverity.Critical,
                Details = new Dictionary<string, object>
                {
                    ["concurrent_peak"] = snapshot.ConcurrentContentionPeak,
                    ["threshold"] = _convoyThreshold
                }
            });
        }

        return Task.FromResult<IReadOnlyList<DiagnosticEvent>>(events);
    }

    private static double Percentile(List<double> sorted, double percentile)
    {
        if (sorted.Count == 0) return 0;
        int index = (int)Math.Ceiling(percentile * sorted.Count) - 1;
        return sorted[Math.Clamp(index, 0, sorted.Count - 1)];
    }

    public void Dispose() => _listener.Dispose();
}

internal sealed class LockContentionEventListener : EventListener
{
    private readonly ConcurrentDictionary<int, DateTime> _pendingContentions = new();
    private readonly ConcurrentBag<double> _durations = new();
    private readonly ConcurrentDictionary<int, long> _threadCounts = new();
    private int _concurrentPeak;
    private int _currentConcurrent;

    private ConcurrentBag<double> _snapshotDurations = new();
    private ConcurrentDictionary<int, long> _snapshotThreadCounts = new();

    protected override void OnEventSourceCreated(EventSource eventSource)
    {
        if (eventSource.Name == "Microsoft-Windows-DotNETRuntime")
        {
            EnableEvents(eventSource, EventLevel.Informational, (EventKeywords)0x4000);
        }
    }

    protected override void OnEventWritten(EventWrittenEventArgs eventData)
    {
        if (eventData.EventId == 81) // ContentionStart
        {
            var threadId = Environment.CurrentManagedThreadId;
            _pendingContentions[threadId] = DateTime.UtcNow;
            _threadCounts.AddOrUpdate(threadId, 1, (_, c) => c + 1);

            var current = Interlocked.Increment(ref _currentConcurrent);
            int peak;
            do { peak = _concurrentPeak; }
            while (current > peak && Interlocked.CompareExchange(ref _concurrentPeak, current, peak) != peak);
        }
        else if (eventData.EventId == 91) // ContentionStop
        {
            Interlocked.Decrement(ref _currentConcurrent);

            if (_pendingContentions.TryRemove(Environment.CurrentManagedThreadId, out var start))
            {
                var durationMs = (DateTime.UtcNow - start).TotalMilliseconds;
                _durations.Add(durationMs);
            }
        }
    }

    public LockContentionSnapshot TakeSnapshot()
    {
        var currentDurations = Interlocked.Exchange(ref _snapshotDurations, _durations);
        var newDurations = new ConcurrentBag<double>();
        Interlocked.Exchange(ref _snapshotDurations, newDurations);

        var deltaDurations = _durations.ToList();

        var currentThreadCounts = new Dictionary<int, long>();
        foreach (var kv in _threadCounts)
        {
            var prev = _snapshotThreadCounts.TryGetValue(kv.Key, out var p) ? p : 0;
            if (kv.Value - prev > 0)
                currentThreadCounts[kv.Key] = kv.Value - prev;
        }

        foreach (var kv in _threadCounts)
            _snapshotThreadCounts[kv.Key] = kv.Value;

        var peak = Interlocked.Exchange(ref _concurrentPeak, _currentConcurrent);

        // Clear collected durations for next cycle
        while (_durations.TryTake(out _)) { }

        return new LockContentionSnapshot
        {
            Durations = deltaDurations,
            ThreadContentionCounts = currentThreadCounts,
            ConcurrentContentionPeak = peak
        };
    }
}

internal sealed class LockContentionSnapshot
{
    public IReadOnlyList<double> Durations { get; init; } = [];
    public IReadOnlyDictionary<int, long> ThreadContentionCounts { get; init; } = new Dictionary<int, long>();
    public int ConcurrentContentionPeak { get; init; }
}
