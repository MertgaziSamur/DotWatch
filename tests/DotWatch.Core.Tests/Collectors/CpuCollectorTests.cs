using DotWatch.Core.Collectors;
using FluentAssertions;
using Xunit;

namespace DotWatch.Core.Tests.Collectors;

public class CpuCollectorTests
{
    [Fact]
    public async Task CollectAsync_ReturnsMetrics()
    {
        var collector = new CpuCollector();

        // First collection establishes baseline
        await collector.CollectAsync();

        // Small delay to get a meaningful delta
        await Task.Delay(100);

        var metrics = await collector.CollectAsync();

        metrics.Should().NotBeEmpty();
        metrics.Should().Contain(m => m.Name == "cpu.usage_percent");
        metrics.Should().Contain(m => m.Name == "cpu.total_processor_time_ms");
    }

    [Fact]
    public async Task CollectAsync_CpuPercentage_IsBetweenZeroAndHundred()
    {
        var collector = new CpuCollector();
        await collector.CollectAsync();
        await Task.Delay(100);

        var metrics = await collector.CollectAsync();
        var cpuPercent = metrics.First(m => m.Name == "cpu.usage_percent");

        cpuPercent.Value.Should().BeGreaterThanOrEqualTo(0);
        cpuPercent.Value.Should().BeLessThanOrEqualTo(100);
        cpuPercent.Unit.Should().Be("%");
    }

    [Fact]
    public void Name_IsCPU()
    {
        var collector = new CpuCollector();
        collector.Name.Should().Be("CPU");
    }
}
