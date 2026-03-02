using System.Collections.Concurrent;
using DotWatch.Core.Abstractions;
using DotWatch.Core.Configuration;
using DotWatch.Core.Models;

namespace DotWatch.EntityFrameworkCore.Monitoring;

/// <summary>
/// Tracks query executions and provides metrics. Shared between the interceptor and the analyzers.
/// </summary>
public sealed class QueryTracker : IMetricCollector
{
    public string Name => "Database";

    private readonly ConcurrentQueue<QueryMetric> _recentQueries = new();
    private readonly DatabaseOptions _options;
    private long _totalQueries;
    private long _snapshotQueries;
    private long _totalSlowQueries;
    private long _snapshotSlowQueries;
    private double _totalDurationMs;
    private double _snapshotDurationMs;
    private readonly object _lock = new();

    /// <remarks>Not thread-safe; intended for read-only access by analyzers during analysis cycles.</remarks>
    internal IEnumerable<QueryMetric> RecentQueries => _recentQueries;

    public QueryTracker(DatabaseOptions? options = null)
    {
        _options = options ?? new DatabaseOptions();
    }

    public void Record(QueryMetric metric)
    {
        _recentQueries.Enqueue(metric);

        while (_recentQueries.Count > 500)
            _recentQueries.TryDequeue(out _);

        lock (_lock)
        {
            Interlocked.Increment(ref _totalQueries);
            _totalDurationMs += metric.Duration.TotalMilliseconds;

            if (metric.IsSlowQuery)
                Interlocked.Increment(ref _totalSlowQueries);
        }
    }

    public Task<IReadOnlyList<MetricSnapshot>> CollectAsync(CancellationToken cancellationToken = default)
    {
        long queryDelta;
        long slowDelta;
        double durationDelta;

        lock (_lock)
        {
            queryDelta = Interlocked.Read(ref _totalQueries) - _snapshotQueries;
            slowDelta = Interlocked.Read(ref _totalSlowQueries) - _snapshotSlowQueries;
            durationDelta = _totalDurationMs - _snapshotDurationMs;

            _snapshotQueries = Interlocked.Read(ref _totalQueries);
            _snapshotSlowQueries = Interlocked.Read(ref _totalSlowQueries);
            _snapshotDurationMs = _totalDurationMs;
        }

        double avgDuration = queryDelta > 0 ? durationDelta / queryDelta : 0;

        var snapshots = new List<MetricSnapshot>
        {
            new()
            {
                Name = "db.queries_total",
                Value = Interlocked.Read(ref _totalQueries),
                Unit = "count",
                Type = MetricType.Counter
            },
            new()
            {
                Name = "db.queries_delta",
                Value = queryDelta,
                Unit = "count",
                Type = MetricType.Gauge
            },
            new()
            {
                Name = "db.slow_queries_delta",
                Value = slowDelta,
                Unit = "count",
                Type = MetricType.Gauge
            },
            new()
            {
                Name = "db.avg_query_duration_ms",
                Value = Math.Round(avgDuration, 2),
                Unit = "ms",
                Type = MetricType.Gauge
            }
        };

        return Task.FromResult<IReadOnlyList<MetricSnapshot>>(snapshots);
    }
}
