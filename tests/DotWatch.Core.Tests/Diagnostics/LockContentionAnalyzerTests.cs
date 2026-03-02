using DotWatch.Core.Diagnostics;
using FluentAssertions;
using Xunit;

namespace DotWatch.Core.Tests.Diagnostics;

[Collection("EventListenerTests")]
public class LockContentionAnalyzerTests
{
    [Fact]
    public async Task AnalyzeAsync_WithNoContention_ShouldReturnEmpty()
    {
        using var analyzer = new LockContentionAnalyzer(convoyThreshold: 3);
        var events = await analyzer.AnalyzeAsync();
        events.Should().BeEmpty();
    }

    [Fact]
    public void Name_ShouldBeLockContentionAnalyzer()
    {
        using var analyzer = new LockContentionAnalyzer();
        analyzer.Name.Should().Be("LockContentionAnalyzer");
    }
}
