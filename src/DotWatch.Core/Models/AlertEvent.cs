namespace DotWatch.Core.Models;

public sealed class AlertEvent
{
    public required string MetricName { get; init; }
    public required double CurrentValue { get; init; }
    public required double ThresholdValue { get; init; }
    public DiagnosticSeverity Severity { get; init; } = DiagnosticSeverity.Warning;
    public string Message { get; init; } = string.Empty;
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
}
