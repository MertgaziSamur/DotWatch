using DotWatch.Core.Collectors;
using FluentAssertions;
using Xunit;

namespace DotWatch.Core.Tests.Collectors;

public class MemoryCollectorTests
{
    [Fact]
    public async Task CollectAsync_ReturnsMemoryMetrics()
    {
        var collector = new MemoryCollector();

        var metrics = await collector.CollectAsync();

        metrics.Should().NotBeEmpty();
        metrics.Should().Contain(m => m.Name == "memory.working_set_mb");
        metrics.Should().Contain(m => m.Name == "memory.private_bytes_mb");
        metrics.Should().Contain(m => m.Name == "memory.gc_total_mb");
        metrics.Should().Contain(m => m.Name == "memory.gc_heap_size_mb");
        metrics.Should().Contain(m => m.Name == "memory.gc_fragmentation_percent");
    }

    [Fact]
    public async Task CollectAsync_WorkingSet_IsPositive()
    {
        var collector = new MemoryCollector();

        var metrics = await collector.CollectAsync();
        var workingSet = metrics.First(m => m.Name == "memory.working_set_mb");

        workingSet.Value.Should().BeGreaterThan(0);
        workingSet.Unit.Should().Be("MB");
    }
}
