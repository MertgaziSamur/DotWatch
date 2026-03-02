using System.Diagnostics;
using DotWatch.Core.Abstractions;
using DotWatch.Core.Models;

namespace DotWatch.Core.Collectors;

public sealed class MemoryCollector : IMetricCollector
{
    public string Name => "Memory";

    public Task<IReadOnlyList<MetricSnapshot>> CollectAsync(CancellationToken cancellationToken = default)
    {
        var process = Process.GetCurrentProcess();
        var gcMemoryInfo = GC.GetGCMemoryInfo();

        var snapshots = new List<MetricSnapshot>
        {
            new()
            {
                Name = "memory.working_set_mb",
                Value = Math.Round(process.WorkingSet64 / (1024.0 * 1024.0), 2),
                Unit = "MB",
                Type = MetricType.Gauge
            },
            new()
            {
                Name = "memory.private_bytes_mb",
                Value = Math.Round(process.PrivateMemorySize64 / (1024.0 * 1024.0), 2),
                Unit = "MB",
                Type = MetricType.Gauge
            },
            new()
            {
                Name = "memory.gc_total_mb",
                Value = Math.Round(GC.GetTotalMemory(false) / (1024.0 * 1024.0), 2),
                Unit = "MB",
                Type = MetricType.Gauge
            },
            new()
            {
                Name = "memory.gc_heap_size_mb",
                Value = Math.Round(gcMemoryInfo.HeapSizeBytes / (1024.0 * 1024.0), 2),
                Unit = "MB",
                Type = MetricType.Gauge
            },
            new()
            {
                Name = "memory.gc_fragmentation_percent",
                Value = gcMemoryInfo.HeapSizeBytes > 0
                    ? Math.Round((double)gcMemoryInfo.FragmentedBytes / gcMemoryInfo.HeapSizeBytes * 100, 2)
                    : 0,
                Unit = "%",
                Type = MetricType.Gauge
            }
        };

        return Task.FromResult<IReadOnlyList<MetricSnapshot>>(snapshots);
    }
}
