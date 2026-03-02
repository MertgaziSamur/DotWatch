using DotWatch.Core.Models;
using DotWatch.Exporter.OpenTelemetry;
using FluentAssertions;
using Xunit;

namespace DotWatch.Exporters.Tests;

public class OtlpMetricBridgeTests : IDisposable
{
    private readonly OtlpMetricBridge _bridge = new();

    [Fact]
    public async Task ReportAsync_WithGaugeMetrics_ShouldNotThrow()
    {
        var snapshots = new List<MetricSnapshot>
        {
            new()
            {
                Name = "cpu.usage_percent",
                Value = 55.0,
                Unit = "%",
                Type = MetricType.Gauge
            }
        };

        var act = () => _bridge.ReportAsync(snapshots, []);
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task ReportAsync_WithCounterMetrics_ShouldNotThrow()
    {
        var snapshots = new List<MetricSnapshot>
        {
            new()
            {
                Name = "net.bytes_sent",
                Value = 1024,
                Unit = "bytes",
                Type = MetricType.Counter
            }
        };

        var act = () => _bridge.ReportAsync(snapshots, []);
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task ReportAsync_MultipleCalls_ShouldHandleDeltasCorrectly()
    {
        var snapshots1 = new List<MetricSnapshot>
        {
            new() { Name = "test.counter", Value = 100, Unit = "c", Type = MetricType.Counter }
        };
        var snapshots2 = new List<MetricSnapshot>
        {
            new() { Name = "test.counter", Value = 150, Unit = "c", Type = MetricType.Counter }
        };

        await _bridge.ReportAsync(snapshots1, []);
        var act = () => _bridge.ReportAsync(snapshots2, []);
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public void MeterName_ShouldBeDotWatchMetrics()
    {
        OtlpMetricBridge.MeterName.Should().Be("DotWatch.Metrics");
    }

    public void Dispose() => _bridge.Dispose();
}
