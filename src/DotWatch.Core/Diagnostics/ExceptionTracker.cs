using System.Collections.Concurrent;
using System.Diagnostics.Tracing;
using DotWatch.Core.Abstractions;
using DotWatch.Core.Models;

namespace DotWatch.Core.Diagnostics;

public sealed class ExceptionTracker : IDiagnosticDetector, IDisposable
{
    public string Name => "ExceptionTracker";

    private readonly ExceptionEventListener _listener;
    private readonly int _stormThreshold;
    private readonly TimeSpan _stormWindow;

    public ExceptionTracker(int stormThreshold = 50, TimeSpan? stormWindow = null)
    {
        _stormThreshold = stormThreshold;
        _stormWindow = stormWindow ?? TimeSpan.FromSeconds(10);
        _listener = new ExceptionEventListener();
    }

    public Task<IReadOnlyList<DiagnosticEvent>> AnalyzeAsync(CancellationToken cancellationToken = default)
    {
        var events = new List<DiagnosticEvent>();
        var snapshot = _listener.TakeSnapshot();

        if (snapshot.ExceptionCount > 0)
        {
            events.Add(new DiagnosticEvent
            {
                DetectorName = Name,
                Message = $"{snapshot.ExceptionCount} exception(s) thrown since last check",
                Severity = DiagnosticSeverity.Info,
                Details = new Dictionary<string, object>
                {
                    ["exception_count"] = snapshot.ExceptionCount,
                    ["top_types"] = string.Join(", ", snapshot.TopExceptionTypes.Take(5)
                        .Select(kv => $"{kv.Key}({kv.Value})"))
                }
            });
        }

        if (snapshot.ExceptionCount >= _stormThreshold)
        {
            events.Add(new DiagnosticEvent
            {
                DetectorName = Name,
                Message = $"Exception storm detected: {snapshot.ExceptionCount} exceptions in observation window (threshold: {_stormThreshold})",
                Severity = DiagnosticSeverity.Critical,
                Details = new Dictionary<string, object>
                {
                    ["exception_count"] = snapshot.ExceptionCount,
                    ["threshold"] = _stormThreshold,
                    ["top_types"] = string.Join(", ", snapshot.TopExceptionTypes.Take(5)
                        .Select(kv => $"{kv.Key}({kv.Value})"))
                }
            });
        }

        return Task.FromResult<IReadOnlyList<DiagnosticEvent>>(events);
    }

    public void Dispose() => _listener.Dispose();
}

internal sealed class ExceptionEventListener : EventListener
{
    private long _exceptionCount;
    private long _snapshotCount;
    private readonly ConcurrentDictionary<string, long> _exceptionTypes = new();
    private readonly ConcurrentDictionary<string, long> _snapshotTypes = new();

    protected override void OnEventSourceCreated(EventSource eventSource)
    {
        if (eventSource.Name == "Microsoft-Windows-DotNETRuntime")
        {
            // ExceptionKeyword = 0x8000
            EnableEvents(eventSource, EventLevel.Informational, (EventKeywords)0x8000);
        }
    }

    protected override void OnEventWritten(EventWrittenEventArgs eventData)
    {
        // ExceptionThrown_V1 = 80
        if (eventData.EventId == 80 && eventData.Payload?.Count > 0)
        {
            Interlocked.Increment(ref _exceptionCount);

            var exceptionType = eventData.Payload[0]?.ToString() ?? "Unknown";
            _exceptionTypes.AddOrUpdate(exceptionType, 1, (_, c) => c + 1);
        }
    }

    public ExceptionSnapshot TakeSnapshot()
    {
        var currentCount = Interlocked.Read(ref _exceptionCount);
        var deltaCount = currentCount - _snapshotCount;
        _snapshotCount = currentCount;

        var topTypes = _exceptionTypes
            .Select(kv => new KeyValuePair<string, long>(kv.Key,
                kv.Value - (_snapshotTypes.TryGetValue(kv.Key, out var prev) ? prev : 0)))
            .Where(kv => kv.Value > 0)
            .OrderByDescending(kv => kv.Value)
            .ToList();

        foreach (var kv in _exceptionTypes)
            _snapshotTypes[kv.Key] = kv.Value;

        return new ExceptionSnapshot
        {
            ExceptionCount = deltaCount,
            TopExceptionTypes = topTypes
        };
    }
}

internal sealed class ExceptionSnapshot
{
    public long ExceptionCount { get; init; }
    public IReadOnlyList<KeyValuePair<string, long>> TopExceptionTypes { get; init; } = [];
}
