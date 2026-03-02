using DotWatch.Core.Diagnostics;
using DotWatch.Core.Models;
using FluentAssertions;
using Xunit;

namespace DotWatch.Core.Tests.Diagnostics;

public class AsyncDiagnosticAnalyzerTests
{
    private readonly AsyncDiagnosticAnalyzer _analyzer = new();

    [Fact]
    public async Task AnalyzeAsync_UnderNormalConditions_ShouldNotReportCritical()
    {
        var events = await _analyzer.AnalyzeAsync();

        events.Should().NotBeNull();
        events.Should().NotContain(e => e.Severity == DiagnosticSeverity.Critical);
    }

    [Fact]
    public async Task AnalyzeAsync_MultipleCalls_ShouldNotCrash()
    {
        for (int i = 0; i < 5; i++)
        {
            var events = await _analyzer.AnalyzeAsync();
            events.Should().NotBeNull();
        }
    }

    [Fact]
    public void Name_ShouldBeAsyncDiagnosticAnalyzer()
    {
        _analyzer.Name.Should().Be("AsyncDiagnosticAnalyzer");
    }
}
