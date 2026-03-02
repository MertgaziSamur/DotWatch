namespace DotWatch.Core.Models;

public sealed class DiagnosticEvent
{
    public required string DetectorName { get; init; }
    public required string Message { get; init; }
    public DiagnosticSeverity Severity { get; init; } = DiagnosticSeverity.Warning;
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
    public IReadOnlyDictionary<string, object> Details { get; init; } = new Dictionary<string, object>();
}
