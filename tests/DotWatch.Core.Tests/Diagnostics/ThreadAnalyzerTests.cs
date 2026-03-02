using DotWatch.Core.Diagnostics;
using FluentAssertions;
using Xunit;

namespace DotWatch.Core.Tests.Diagnostics;

public class ThreadAnalyzerTests
{
    [Fact]
    public async Task AnalyzeAsync_FirstCall_DoesNotDetectSpike()
    {
        var analyzer = new ThreadAnalyzer();

        var events = await analyzer.AnalyzeAsync();

        // First call establishes baseline, no spike should be detected
        events.Where(e => e.Message.Contains("spike")).Should().BeEmpty();
    }

    [Fact]
    public async Task AnalyzeAsync_ReturnsValidEvents()
    {
        var analyzer = new ThreadAnalyzer();

        var events = await analyzer.AnalyzeAsync();

        events.Should().NotBeNull();
    }

    [Fact]
    public void Name_IsThreadAnalyzer()
    {
        var analyzer = new ThreadAnalyzer();
        analyzer.Name.Should().Be("ThreadAnalyzer");
    }
}
