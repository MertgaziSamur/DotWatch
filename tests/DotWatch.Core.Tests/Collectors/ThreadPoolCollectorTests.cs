using DotWatch.Core.Collectors;
using FluentAssertions;
using Xunit;

namespace DotWatch.Core.Tests.Collectors;

public class ThreadPoolCollectorTests
{
    [Fact]
    public async Task CollectAsync_ReturnsThreadPoolMetrics()
    {
        var collector = new ThreadPoolCollector();

        var metrics = await collector.CollectAsync();

        metrics.Should().NotBeEmpty();
        metrics.Should().Contain(m => m.Name == "threadpool.worker_threads_active");
        metrics.Should().Contain(m => m.Name == "threadpool.thread_count");
        metrics.Should().Contain(m => m.Name == "threadpool.pending_work_items");
        metrics.Should().Contain(m => m.Name == "threadpool.completed_work_items");
        metrics.Should().Contain(m => m.Name == "threadpool.worker_utilization_percent");
    }

    [Fact]
    public async Task CollectAsync_ThreadCount_IsPositive()
    {
        var collector = new ThreadPoolCollector();

        var metrics = await collector.CollectAsync();
        var threadCount = metrics.First(m => m.Name == "threadpool.thread_count");

        threadCount.Value.Should().BeGreaterThan(0);
    }
}
