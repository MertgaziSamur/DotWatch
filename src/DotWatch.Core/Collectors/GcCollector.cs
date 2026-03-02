using DotWatch.Core.Abstractions;
using DotWatch.Core.Models;

namespace DotWatch.Core.Collectors;

public sealed class GcCollector : IMetricCollector
{
    public string Name => "GC";

    private int _previousGen0;
    private int _previousGen1;
    private int _previousGen2;

    public Task<IReadOnlyList<MetricSnapshot>> CollectAsync(CancellationToken cancellationToken = default)
    {
        var gen0 = GC.CollectionCount(0);
        var gen1 = GC.CollectionCount(1);
        var gen2 = GC.CollectionCount(2);
        var gcInfo = GC.GetGCMemoryInfo();

        var snapshots = new List<MetricSnapshot>
        {
            new()
            {
                Name = "gc.gen0_collections",
                Value = gen0,
                Unit = "count",
                Type = MetricType.Counter
            },
            new()
            {
                Name = "gc.gen1_collections",
                Value = gen1,
                Unit = "count",
                Type = MetricType.Counter
            },
            new()
            {
                Name = "gc.gen2_collections",
                Value = gen2,
                Unit = "count",
                Type = MetricType.Counter
            },
            new()
            {
                Name = "gc.gen0_delta",
                Value = gen0 - _previousGen0,
                Unit = "count",
                Type = MetricType.Gauge
            },
            new()
            {
                Name = "gc.gen1_delta",
                Value = gen1 - _previousGen1,
                Unit = "count",
                Type = MetricType.Gauge
            },
            new()
            {
                Name = "gc.gen2_delta",
                Value = gen2 - _previousGen2,
                Unit = "count",
                Type = MetricType.Gauge
            },
            new()
            {
                Name = "gc.total_allocated_mb",
                Value = Math.Round(GC.GetTotalAllocatedBytes() / (1024.0 * 1024.0), 2),
                Unit = "MB",
                Type = MetricType.Counter
            },
            new()
            {
                Name = "gc.pause_time_percent",
                Value = Math.Round(gcInfo.PauseTimePercentage, 2),
                Unit = "%",
                Type = MetricType.Gauge
            }
        };

        _previousGen0 = gen0;
        _previousGen1 = gen1;
        _previousGen2 = gen2;

        return Task.FromResult<IReadOnlyList<MetricSnapshot>>(snapshots);
    }
}
