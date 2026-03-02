using DotWatch.Core.Collectors;
using FluentAssertions;
using Xunit;

namespace DotWatch.Core.Tests.Collectors;

public class GcCollectorTests
{
    [Fact]
    public async Task CollectAsync_ReturnsGcMetrics()
    {
        var collector = new GcCollector();

        var metrics = await collector.CollectAsync();

        metrics.Should().NotBeEmpty();
        metrics.Should().Contain(m => m.Name == "gc.gen0_collections");
        metrics.Should().Contain(m => m.Name == "gc.gen1_collections");
        metrics.Should().Contain(m => m.Name == "gc.gen2_collections");
        metrics.Should().Contain(m => m.Name == "gc.total_allocated_mb");
        metrics.Should().Contain(m => m.Name == "gc.pause_time_percent");
    }

    [Fact]
    public async Task CollectAsync_CollectionCounts_AreNonNegative()
    {
        var collector = new GcCollector();

        var metrics = await collector.CollectAsync();

        foreach (var metric in metrics.Where(m => m.Name.Contains("collections")))
        {
            metric.Value.Should().BeGreaterThanOrEqualTo(0);
        }
    }
}
