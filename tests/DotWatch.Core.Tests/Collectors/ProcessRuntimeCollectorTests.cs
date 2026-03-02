using DotWatch.Core.Collectors;
using DotWatch.Core.Models;
using FluentAssertions;
using Xunit;

namespace DotWatch.Core.Tests.Collectors;

public class ProcessRuntimeCollectorTests
{
    private readonly ProcessRuntimeCollector _collector = new();

    [Fact]
    public async Task CollectAsync_ShouldReturnProcessMetrics()
    {
        var metrics = await _collector.CollectAsync();

        metrics.Should().NotBeEmpty();
        metrics.Should().Contain(m => m.Name == "process.handle_count");
        metrics.Should().Contain(m => m.Name == "process.uptime_seconds");
        metrics.Should().Contain(m => m.Name == "process.thread_count");
        metrics.Should().Contain(m => m.Name == "process.virtual_memory_mb");
    }

    [Fact]
    public async Task CollectAsync_ShouldReturnRuntimeMetrics()
    {
        var metrics = await _collector.CollectAsync();

        metrics.Should().Contain(m => m.Name == "runtime.assembly_count");
        metrics.Should().Contain(m => m.Name == "runtime.is_server_gc");
        metrics.Should().Contain(m => m.Name == "runtime.gc_latency_mode");
    }

    [Fact]
    public async Task CollectAsync_HandleCount_ShouldBePositive()
    {
        var metrics = await _collector.CollectAsync();
        var handleCount = metrics.First(m => m.Name == "process.handle_count");
        handleCount.Value.Should().BeGreaterThan(0);
        handleCount.Type.Should().Be(MetricType.Gauge);
    }

    [Fact]
    public async Task CollectAsync_UptimeSeconds_ShouldBePositive()
    {
        var metrics = await _collector.CollectAsync();
        var uptime = metrics.First(m => m.Name == "process.uptime_seconds");
        uptime.Value.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task CollectAsync_AssemblyCount_ShouldBePositive()
    {
        var metrics = await _collector.CollectAsync();
        var assemblies = metrics.First(m => m.Name == "runtime.assembly_count");
        assemblies.Value.Should().BeGreaterThan(0);
    }

    [Fact]
    public void Name_ShouldBeProcessRuntime()
    {
        _collector.Name.Should().Be("ProcessRuntime");
    }
}
