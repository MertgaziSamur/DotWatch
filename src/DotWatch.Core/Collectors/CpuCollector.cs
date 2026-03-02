using System.Diagnostics;
using DotWatch.Core.Abstractions;
using DotWatch.Core.Models;

namespace DotWatch.Core.Collectors;

public sealed class CpuCollector : IMetricCollector
{
    public string Name => "CPU";

    private TimeSpan _previousCpuTime;
    private DateTime _previousTimestamp;
    private readonly int _processorCount = Environment.ProcessorCount;

    public CpuCollector()
    {
        var process = Process.GetCurrentProcess();
        _previousCpuTime = process.TotalProcessorTime;
        _previousTimestamp = DateTime.UtcNow;
    }

    public Task<IReadOnlyList<MetricSnapshot>> CollectAsync(CancellationToken cancellationToken = default)
    {
        var process = Process.GetCurrentProcess();
        var currentCpuTime = process.TotalProcessorTime;
        var currentTimestamp = DateTime.UtcNow;

        var cpuTimeDelta = (currentCpuTime - _previousCpuTime).TotalMilliseconds;
        var wallTimeDelta = (currentTimestamp - _previousTimestamp).TotalMilliseconds;

        double cpuPercent = 0;
        if (wallTimeDelta > 0)
        {
            cpuPercent = cpuTimeDelta / (wallTimeDelta * _processorCount) * 100.0;
            cpuPercent = Math.Clamp(cpuPercent, 0, 100);
        }

        _previousCpuTime = currentCpuTime;
        _previousTimestamp = currentTimestamp;

        var snapshots = new List<MetricSnapshot>
        {
            new()
            {
                Name = "cpu.usage_percent",
                Value = Math.Round(cpuPercent, 2),
                Unit = "%",
                Type = MetricType.Gauge,
                Tags = new Dictionary<string, string>
                {
                    ["processor_count"] = _processorCount.ToString()
                }
            },
            new()
            {
                Name = "cpu.total_processor_time_ms",
                Value = currentCpuTime.TotalMilliseconds,
                Unit = "ms",
                Type = MetricType.Counter
            }
        };

        return Task.FromResult<IReadOnlyList<MetricSnapshot>>(snapshots);
    }
}
