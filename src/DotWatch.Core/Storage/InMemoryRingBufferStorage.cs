using DotWatch.Core.Abstractions;
using DotWatch.Core.Models;

namespace DotWatch.Core.Storage;

public sealed class InMemoryRingBufferStorage : IStorageProvider
{
    private readonly MetricSnapshot[] _metricBuffer;
    private readonly DiagnosticEvent[] _eventBuffer;
    private int _metricHead;
    private int _metricCount;
    private int _eventHead;
    private int _eventCount;
    private readonly object _metricLock = new();
    private readonly object _eventLock = new();

    public InMemoryRingBufferStorage(int metricCapacity = 10_000, int eventCapacity = 1_000)
    {
        _metricBuffer = new MetricSnapshot[metricCapacity];
        _eventBuffer = new DiagnosticEvent[eventCapacity];
    }

    public Task StoreAsync(IEnumerable<MetricSnapshot> snapshots, CancellationToken cancellationToken = default)
    {
        lock (_metricLock)
        {
            foreach (var snapshot in snapshots)
            {
                _metricBuffer[_metricHead] = snapshot;
                _metricHead = (_metricHead + 1) % _metricBuffer.Length;
                if (_metricCount < _metricBuffer.Length)
                    _metricCount++;
            }
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<MetricSnapshot>> QueryAsync(MetricQuery query, CancellationToken cancellationToken = default)
    {
        lock (_metricLock)
        {
            var results = GetAllMetrics();

            if (query.MetricName is not null)
                results = results.Where(s => s.Name == query.MetricName);

            if (query.From.HasValue)
                results = results.Where(s => s.Timestamp >= query.From.Value);

            if (query.To.HasValue)
                results = results.Where(s => s.Timestamp <= query.To.Value);

            if (query.TagFilters is { Count: > 0 })
            {
                results = results.Where(s =>
                    query.TagFilters.All(f => s.Tags.TryGetValue(f.Key, out var v) && v == f.Value));
            }

            var list = results.OrderByDescending(s => s.Timestamp);

            return Task.FromResult<IReadOnlyList<MetricSnapshot>>(
                query.Limit.HasValue ? list.Take(query.Limit.Value).ToList() : list.ToList());
        }
    }

    public Task StoreEventAsync(DiagnosticEvent diagnosticEvent, CancellationToken cancellationToken = default)
    {
        lock (_eventLock)
        {
            _eventBuffer[_eventHead] = diagnosticEvent;
            _eventHead = (_eventHead + 1) % _eventBuffer.Length;
            if (_eventCount < _eventBuffer.Length)
                _eventCount++;
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<DiagnosticEvent>> GetEventsAsync(int count = 50, CancellationToken cancellationToken = default)
    {
        lock (_eventLock)
        {
            var events = GetAllEvents()
                .OrderByDescending(e => e.Timestamp)
                .Take(count)
                .ToList();

            return Task.FromResult<IReadOnlyList<DiagnosticEvent>>(events);
        }
    }

    private IEnumerable<MetricSnapshot> GetAllMetrics()
    {
        if (_metricCount == 0) yield break;

        int start = _metricCount < _metricBuffer.Length
            ? 0
            : _metricHead;

        for (int i = 0; i < _metricCount; i++)
        {
            int index = (start + i) % _metricBuffer.Length;
            yield return _metricBuffer[index];
        }
    }

    private IEnumerable<DiagnosticEvent> GetAllEvents()
    {
        if (_eventCount == 0) yield break;

        int start = _eventCount < _eventBuffer.Length
            ? 0
            : _eventHead;

        for (int i = 0; i < _eventCount; i++)
        {
            int index = (start + i) % _eventBuffer.Length;
            yield return _eventBuffer[index];
        }
    }
}
