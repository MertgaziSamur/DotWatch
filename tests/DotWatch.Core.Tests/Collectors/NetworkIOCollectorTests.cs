using DotWatch.Core.Collectors;
using DotWatch.Core.Models;
using FluentAssertions;
using Xunit;

namespace DotWatch.Core.Tests.Collectors;

[Collection("EventListenerTests")]
public class NetworkIOCollectorTests
{
    [Fact]
    public async Task CollectAsync_ShouldReturnNetworkMetrics()
    {
        using var collector = new NetworkIOCollector();
        var metrics = await collector.CollectAsync();

        metrics.Should().NotBeEmpty();
        metrics.Should().Contain(m => m.Name == "net.bytes_sent");
        metrics.Should().Contain(m => m.Name == "net.bytes_received");
        metrics.Should().Contain(m => m.Name == "net.active_connections");
        metrics.Should().Contain(m => m.Name == "net.dns_lookups_total");
        metrics.Should().Contain(m => m.Name == "net.http_requests_started");
        metrics.Should().Contain(m => m.Name == "net.http_requests_failed");
    }

    [Fact]
    public async Task CollectAsync_CounterMetrics_ShouldBeCounterType()
    {
        using var collector = new NetworkIOCollector();
        var metrics = await collector.CollectAsync();

        metrics.First(m => m.Name == "net.bytes_sent").Type.Should().Be(MetricType.Counter);
        metrics.First(m => m.Name == "net.bytes_received").Type.Should().Be(MetricType.Counter);
        metrics.First(m => m.Name == "net.http_requests_started").Type.Should().Be(MetricType.Counter);
    }

    [Fact]
    public async Task CollectAsync_GaugeMetrics_ShouldBeGaugeType()
    {
        using var collector = new NetworkIOCollector();
        var metrics = await collector.CollectAsync();

        metrics.First(m => m.Name == "net.active_connections").Type.Should().Be(MetricType.Gauge);
        metrics.First(m => m.Name == "net.dns_avg_duration_ms").Type.Should().Be(MetricType.Gauge);
    }

    [Fact]
    public void Name_ShouldBeNetworkIO()
    {
        using var collector = new NetworkIOCollector();
        collector.Name.Should().Be("NetworkIO");
    }
}
