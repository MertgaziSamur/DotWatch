using System.Collections.Concurrent;
using DotWatch.Core.Abstractions;
using DotWatch.Core.Models;

namespace DotWatch.AspNetCore;

public sealed class HttpMetricsCollector : IMetricCollector
{
    public string Name => "HTTP";

    private long _totalRequests;
    private long _snapshotRequests;
    private long _totalErrorRequests;
    private long _snapshotErrorRequests;
    private double _totalDurationMs;
    private double _snapshotDurationMs;
    private double _maxDurationMs;
    private readonly ConcurrentDictionary<string, long> _endpointCounts = new();
    private readonly object _lock = new();

    public void Record(string method, string path, int statusCode, TimeSpan duration)
    {
        lock (_lock)
        {
            Interlocked.Increment(ref _totalRequests);
            _totalDurationMs += duration.TotalMilliseconds;

            if (duration.TotalMilliseconds > _maxDurationMs)
                _maxDurationMs = duration.TotalMilliseconds;

            if (statusCode >= 400)
                Interlocked.Increment(ref _totalErrorRequests);
        }

        var key = $"{method} {path}";
        _endpointCounts.AddOrUpdate(key, 1, (_, count) => count + 1);
    }

    public Task<IReadOnlyList<MetricSnapshot>> CollectAsync(CancellationToken cancellationToken = default)
    {
        long requestsDelta;
        long errorsDelta;
        double durationDelta;
        double maxDuration;

        lock (_lock)
        {
            requestsDelta = Interlocked.Read(ref _totalRequests) - _snapshotRequests;
            errorsDelta = Interlocked.Read(ref _totalErrorRequests) - _snapshotErrorRequests;
            durationDelta = _totalDurationMs - _snapshotDurationMs;
            maxDuration = _maxDurationMs;

            _snapshotRequests = Interlocked.Read(ref _totalRequests);
            _snapshotErrorRequests = Interlocked.Read(ref _totalErrorRequests);
            _snapshotDurationMs = _totalDurationMs;
            _maxDurationMs = 0;
        }

        double avgDuration = requestsDelta > 0 ? durationDelta / requestsDelta : 0;

        var snapshots = new List<MetricSnapshot>
        {
            new()
            {
                Name = "http.requests_total",
                Value = Interlocked.Read(ref _totalRequests),
                Unit = "count",
                Type = MetricType.Counter
            },
            new()
            {
                Name = "http.requests_delta",
                Value = requestsDelta,
                Unit = "count",
                Type = MetricType.Gauge
            },
            new()
            {
                Name = "http.errors_delta",
                Value = errorsDelta,
                Unit = "count",
                Type = MetricType.Gauge
            },
            new()
            {
                Name = "http.avg_duration_ms",
                Value = Math.Round(avgDuration, 2),
                Unit = "ms",
                Type = MetricType.Gauge
            },
            new()
            {
                Name = "http.max_duration_ms",
                Value = Math.Round(maxDuration, 2),
                Unit = "ms",
                Type = MetricType.Gauge
            }
        };

        return Task.FromResult<IReadOnlyList<MetricSnapshot>>(snapshots);
    }
}
