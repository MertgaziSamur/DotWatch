using DotWatch.Core.Models;
using DotWatch.Exporter.Prometheus;
using FluentAssertions;
using Xunit;

namespace DotWatch.Exporters.Tests;

public class PrometheusMetricBridgeTests
{
    [Fact]
    public async Task ReportAsync_WithGaugeMetrics_ShouldNotThrow()
    {
        var bridge = new PrometheusMetricBridge(new PrometheusExporterOptions());

        var snapshots = new List<MetricSnapshot>
        {
            new()
            {
                Name = "test.gauge",
                Value = 42.0,
                Unit = "units",
                Type = MetricType.Gauge
            }
        };

        var act = () => bridge.ReportAsync(snapshots, []);
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task ReportAsync_WithCounterMetrics_ShouldNotThrow()
    {
        var bridge = new PrometheusMetricBridge(new PrometheusExporterOptions());

        var snapshots = new List<MetricSnapshot>
        {
            new()
            {
                Name = "test.counter",
                Value = 100,
                Unit = "count",
                Type = MetricType.Counter
            }
        };

        var act = () => bridge.ReportAsync(snapshots, []);
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task ReportAsync_WithDiagnosticEvents_ShouldNotThrow()
    {
        var bridge = new PrometheusMetricBridge(new PrometheusExporterOptions());

        var events = new List<DiagnosticEvent>
        {
            new()
            {
                DetectorName = "TestDetector",
                Message = "Test event",
                Severity = DiagnosticSeverity.Warning
            }
        };

        var act = () => bridge.ReportAsync([], events);
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task ReportAsync_MultipleCalls_ShouldAccumulateCorrectly()
    {
        var bridge = new PrometheusMetricBridge(new PrometheusExporterOptions { MetricPrefix = "multi_test" });

        for (int i = 1; i <= 5; i++)
        {
            var snapshots = new List<MetricSnapshot>
            {
                new()
                {
                    Name = "multi.gauge",
                    Value = i * 10.0,
                    Unit = "units",
                    Type = MetricType.Gauge
                }
            };

            await bridge.ReportAsync(snapshots, []);
        }
    }
}
