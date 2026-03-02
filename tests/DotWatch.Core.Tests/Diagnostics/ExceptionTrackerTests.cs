using DotWatch.Core.Diagnostics;
using FluentAssertions;
using Xunit;

namespace DotWatch.Core.Tests.Diagnostics;

[Collection("EventListenerTests")]
public class ExceptionTrackerTests
{
    [Fact]
    public async Task AnalyzeAsync_WithNoExceptions_ShouldReturnEmpty()
    {
        using var tracker = new ExceptionTracker(stormThreshold: 10);
        var events = await tracker.AnalyzeAsync();
        events.Should().BeEmpty();
    }

    [Fact]
    public void Name_ShouldBeExceptionTracker()
    {
        using var tracker = new ExceptionTracker();
        tracker.Name.Should().Be("ExceptionTracker");
    }
}
