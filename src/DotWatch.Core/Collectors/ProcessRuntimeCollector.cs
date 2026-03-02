using System.Diagnostics;
using System.Runtime;
using DotWatch.Core.Abstractions;
using DotWatch.Core.Models;

namespace DotWatch.Core.Collectors;

public sealed class ProcessRuntimeCollector : IMetricCollector
{
    public string Name => "ProcessRuntime";

    public Task<IReadOnlyList<MetricSnapshot>> CollectAsync(CancellationToken cancellationToken = default)
    {
        var process = Process.GetCurrentProcess();

        var snapshots = new List<MetricSnapshot>
        {
            new()
            {
                Name = "process.handle_count",
                Value = process.HandleCount,
                Unit = "handles",
                Type = MetricType.Gauge
            },
            new()
            {
                Name = "process.uptime_seconds",
                Value = Math.Round((DateTimeOffset.UtcNow - process.StartTime.ToUniversalTime()).TotalSeconds, 1),
                Unit = "s",
                Type = MetricType.Gauge
            },
            new()
            {
                Name = "process.thread_count",
                Value = process.Threads.Count,
                Unit = "threads",
                Type = MetricType.Gauge
            },
            new()
            {
                Name = "process.virtual_memory_mb",
                Value = Math.Round(process.VirtualMemorySize64 / (1024.0 * 1024.0), 2),
                Unit = "MB",
                Type = MetricType.Gauge
            },
            new()
            {
                Name = "process.paged_memory_mb",
                Value = Math.Round(process.PagedMemorySize64 / (1024.0 * 1024.0), 2),
                Unit = "MB",
                Type = MetricType.Gauge
            },
            new()
            {
                Name = "runtime.assembly_count",
                Value = AppDomain.CurrentDomain.GetAssemblies().Length,
                Unit = "assemblies",
                Type = MetricType.Gauge
            },
            new()
            {
                Name = "runtime.is_server_gc",
                Value = GCSettings.IsServerGC ? 1 : 0,
                Unit = "bool",
                Type = MetricType.Gauge
            },
            new()
            {
                Name = "runtime.gc_latency_mode",
                Value = (int)GCSettings.LatencyMode,
                Unit = "enum",
                Type = MetricType.Gauge,
                Tags = new Dictionary<string, string>
                {
                    ["mode"] = GCSettings.LatencyMode.ToString()
                }
            }
        };

        return Task.FromResult<IReadOnlyList<MetricSnapshot>>(snapshots);
    }
}
