namespace DotWatch.Storage.Relational.Data.Entities;

public sealed class MetricEntity
{
    public long Id { get; set; }
    public required string Name { get; set; }
    public double Value { get; set; }
    public string Unit { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    /// <summary>UTC ticks for cross-database compatibility.</summary>
    public long TimestampTicks { get; set; }
    public string? Tags { get; set; }
}
