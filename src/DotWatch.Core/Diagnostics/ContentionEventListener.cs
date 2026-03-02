using System.Collections.Concurrent;
using System.Diagnostics.Tracing;

namespace DotWatch.Core.Diagnostics;

internal sealed class ContentionEventListener : EventListener
{
    private long _totalContentionCount;
    private double _totalContentionDurationNs;
    private double _maxContentionDurationNs;
    private long _snapshotContentionCount;
    private double _snapshotContentionDurationNs;
    private double _snapshotMaxContentionDurationNs;
    private readonly object _lock = new();
    private readonly ConcurrentDictionary<int, DateTime> _pendingContentions = new();

    protected override void OnEventSourceCreated(EventSource eventSource)
    {
        if (eventSource.Name == "Microsoft-Windows-DotNETRuntime")
        {
            // ContentionKeyword = 0x4000
            EnableEvents(eventSource, EventLevel.Informational, (EventKeywords)0x4000);
        }
    }

    protected override void OnEventWritten(EventWrittenEventArgs eventData)
    {
        // ContentionStart = 81, ContentionStop = 91
        if (eventData.EventId == 81)
        {
            _pendingContentions[Environment.CurrentManagedThreadId] = DateTime.UtcNow;
        }
        else if (eventData.EventId == 91)
        {
            if (_pendingContentions.TryRemove(Environment.CurrentManagedThreadId, out var startTime))
            {
                var durationNs = (DateTime.UtcNow - startTime).TotalMilliseconds * 1_000_000;

                lock (_lock)
                {
                    Interlocked.Increment(ref _totalContentionCount);
                    _totalContentionDurationNs += durationNs;
                    if (durationNs > _maxContentionDurationNs)
                        _maxContentionDurationNs = durationNs;
                }
            }
        }
    }

    public ContentionSnapshot TakeSnapshot()
    {
        lock (_lock)
        {
            var count = Interlocked.Read(ref _totalContentionCount) - _snapshotContentionCount;
            var duration = _totalContentionDurationNs - _snapshotContentionDurationNs;
            var max = _maxContentionDurationNs - _snapshotMaxContentionDurationNs;

            _snapshotContentionCount = Interlocked.Read(ref _totalContentionCount);
            _snapshotContentionDurationNs = _totalContentionDurationNs;
            _snapshotMaxContentionDurationNs = _maxContentionDurationNs;

            return new ContentionSnapshot
            {
                TotalContentionCount = count,
                TotalContentionDurationMs = duration / 1_000_000.0,
                MaxContentionDurationMs = (max > 0 ? max : 0) / 1_000_000.0
            };
        }
    }
}
