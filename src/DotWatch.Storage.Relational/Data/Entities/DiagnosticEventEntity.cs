namespace DotWatch.Storage.Relational.Data.Entities;

public sealed class DiagnosticEventEntity
{
    public long Id { get; set; }
    public required string DetectorName { get; set; }
    public required string Message { get; set; }
    public string Severity { get; set; } = string.Empty;
    /// <summary>UTC ticks for cross-database compatibility.</summary>
    public long TimestampTicks { get; set; }
    public string? Details { get; set; }
}
