namespace DotWatch.Core.Models;

public sealed class MetricSnapshot
{
    public required string Name { get; init; }
    public required double Value { get; init; }
    public string Unit { get; init; } = string.Empty;
    public MetricType Type { get; init; } = MetricType.Gauge;
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
    public IReadOnlyDictionary<string, string> Tags { get; init; } = new Dictionary<string, string>();

    public override string ToString() => $"[{Timestamp:HH:mm:ss}] {Name} = {Value} {Unit}";
}
