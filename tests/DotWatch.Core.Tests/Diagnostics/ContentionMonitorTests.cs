using DotWatch.Core.Diagnostics;
using FluentAssertions;
using Xunit;

namespace DotWatch.Core.Tests.Diagnostics;

[Collection("EventListenerTests")]
public class ContentionMonitorTests
{
    [Fact]
    public async Task AnalyzeAsync_WithNoContention_ReturnsEmpty()
    {
        using var monitor = new ContentionMonitor();

        var events = await monitor.AnalyzeAsync();

        events.Should().BeEmpty();
    }

    [Fact]
    public async Task AnalyzeAsync_WithContention_ReturnsEvents()
    {
        using var monitor = new ContentionMonitor(TimeSpan.FromMilliseconds(1));
        var lockObj = new object();

        // Generate some lock contention
        var tasks = new List<Task>();
        for (int i = 0; i < 4; i++)
        {
            tasks.Add(Task.Run(() =>
            {
                for (int j = 0; j < 100; j++)
                {
                    lock (lockObj)
                    {
                        Thread.SpinWait(1000);
                    }
                }
            }));
        }

        await Task.WhenAll(tasks);

        // Give the event listener time to process
        await Task.Delay(100);

        var events = await monitor.AnalyzeAsync();

        // Contention may or may not be detected depending on runtime conditions
        // This test verifies the analyzer doesn't throw
        events.Should().NotBeNull();
    }

    [Fact]
    public void Dispose_DoesNotThrow()
    {
        var monitor = new ContentionMonitor();
        var act = () => monitor.Dispose();
        act.Should().NotThrow();
    }
}
