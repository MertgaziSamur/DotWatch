using DotWatch.Core.Models;
using DotWatch.Core.Storage;
using FluentAssertions;
using Xunit;

namespace DotWatch.Core.Tests.Storage;

public class InMemoryRingBufferStorageTests
{
    [Fact]
    public async Task StoreAndQuery_ReturnsStoredMetrics()
    {
        var storage = new InMemoryRingBufferStorage();
        var snapshots = new[]
        {
            new MetricSnapshot { Name = "test.metric", Value = 42.0, Unit = "count" }
        };

        await storage.StoreAsync(snapshots);
        var result = await storage.QueryAsync(new MetricQuery { MetricName = "test.metric" });

        result.Should().HaveCount(1);
        result[0].Name.Should().Be("test.metric");
        result[0].Value.Should().Be(42.0);
    }

    [Fact]
    public async Task RingBuffer_EvictsOldestWhenFull()
    {
        var storage = new InMemoryRingBufferStorage(metricCapacity: 3);

        for (int i = 0; i < 5; i++)
        {
            await storage.StoreAsync([new MetricSnapshot { Name = $"metric.{i}", Value = i }]);
        }

        var result = await storage.QueryAsync(new MetricQuery());

        result.Should().HaveCount(3);
        result.Should().NotContain(m => m.Name == "metric.0");
        result.Should().NotContain(m => m.Name == "metric.1");
        result.Should().Contain(m => m.Name == "metric.2");
        result.Should().Contain(m => m.Name == "metric.3");
        result.Should().Contain(m => m.Name == "metric.4");
    }

    [Fact]
    public async Task Query_WithLimit_ReturnsLimitedResults()
    {
        var storage = new InMemoryRingBufferStorage();

        for (int i = 0; i < 10; i++)
        {
            await storage.StoreAsync([new MetricSnapshot { Name = "test", Value = i }]);
        }

        var result = await storage.QueryAsync(new MetricQuery { Limit = 3 });

        result.Should().HaveCount(3);
    }

    [Fact]
    public async Task StoreAndGetEvents_Works()
    {
        var storage = new InMemoryRingBufferStorage();

        await storage.StoreEventAsync(new DiagnosticEvent
        {
            DetectorName = "Test",
            Message = "Test event",
            Severity = DiagnosticSeverity.Warning
        });

        var events = await storage.GetEventsAsync();

        events.Should().HaveCount(1);
        events[0].Message.Should().Be("Test event");
    }

    [Fact]
    public async Task EventBuffer_EvictsOldestWhenFull()
    {
        var storage = new InMemoryRingBufferStorage(eventCapacity: 2);

        for (int i = 0; i < 4; i++)
        {
            await storage.StoreEventAsync(new DiagnosticEvent
            {
                DetectorName = "Test",
                Message = $"Event {i}"
            });
        }

        var events = await storage.GetEventsAsync(10);

        events.Should().HaveCount(2);
        events.Should().NotContain(e => e.Message == "Event 0");
        events.Should().NotContain(e => e.Message == "Event 1");
    }

    [Fact]
    public async Task Query_WithTimeFilter_FiltersCorrectly()
    {
        var storage = new InMemoryRingBufferStorage();
        var now = DateTimeOffset.UtcNow;

        await storage.StoreAsync([
            new MetricSnapshot { Name = "old", Value = 1, Timestamp = now.AddMinutes(-10) },
            new MetricSnapshot { Name = "new", Value = 2, Timestamp = now }
        ]);

        var result = await storage.QueryAsync(new MetricQuery { From = now.AddMinutes(-5) });

        result.Should().HaveCount(1);
        result[0].Name.Should().Be("new");
    }
}
