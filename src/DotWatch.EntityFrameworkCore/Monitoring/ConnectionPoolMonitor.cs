using DotWatch.Core.Abstractions;
using DotWatch.Core.Models;
using DotWatch.EntityFrameworkCore.Internal;

namespace DotWatch.EntityFrameworkCore.Monitoring;

/// <summary>
/// Monitors ADO.NET connection pool metrics via the Microsoft.Data.SqlClient
/// or System.Data.SqlClient EventSource.
/// </summary>
public sealed class ConnectionPoolMonitor : IMetricCollector, IDisposable
{
    public string Name => "ConnectionPool";

    private readonly ConnectionPoolEventListener _listener;

    public ConnectionPoolMonitor()
    {
        _listener = new ConnectionPoolEventListener();
    }

    public Task<IReadOnlyList<MetricSnapshot>> CollectAsync(CancellationToken cancellationToken = default)
    {
        var stats = _listener.GetStats();

        var snapshots = new List<MetricSnapshot>
        {
            new()
            {
                Name = "db.connection_pool.active",
                Value = stats.ActiveConnections,
                Unit = "connections",
                Type = MetricType.Gauge
            },
            new()
            {
                Name = "db.connection_pool.idle",
                Value = stats.IdleConnections,
                Unit = "connections",
                Type = MetricType.Gauge
            },
            new()
            {
                Name = "db.connection_pool.total_opened",
                Value = stats.TotalOpened,
                Unit = "count",
                Type = MetricType.Counter
            },
            new()
            {
                Name = "db.connection_pool.total_closed",
                Value = stats.TotalClosed,
                Unit = "count",
                Type = MetricType.Counter
            }
        };

        return Task.FromResult<IReadOnlyList<MetricSnapshot>>(snapshots);
    }

    public void Dispose() => _listener.Dispose();
}
