namespace DotWatch.Core.Models;

public sealed class QueryMetric
{
    public required string CommandText { get; init; }
    public required TimeSpan Duration { get; init; }
    public int ParameterCount { get; init; }
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
    public bool IsSlowQuery { get; init; }
    public string? ConnectionId { get; init; }
}
