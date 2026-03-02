using DotWatch.Core.Abstractions;
using DotWatch.Core.Models;
using Microsoft.Extensions.Logging;

namespace DotWatch.Core.Reporters;

public sealed class LoggerReporter : IMetricReporter
{
    private readonly ILogger<LoggerReporter> _logger;

    public LoggerReporter(ILogger<LoggerReporter> logger)
    {
        _logger = logger;
    }

    public Task ReportAsync(IReadOnlyList<MetricSnapshot> snapshots, IReadOnlyList<DiagnosticEvent> events,
        CancellationToken cancellationToken = default)
    {
        foreach (var metric in snapshots)
        {
            _logger.LogInformation("DotWatch Metric: {MetricName} = {Value} {Unit}",
                metric.Name, metric.Value, metric.Unit);
        }

        foreach (var evt in events)
        {
            var logLevel = evt.Severity switch
            {
                DiagnosticSeverity.Critical => LogLevel.Critical,
                DiagnosticSeverity.Warning => LogLevel.Warning,
                _ => LogLevel.Information
            };

            _logger.Log(logLevel, "DotWatch Diagnostic [{DetectorName}]: {Message}",
                evt.DetectorName, evt.Message);
        }

        return Task.CompletedTask;
    }
}
