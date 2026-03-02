namespace DotWatch.Core.Models;

public sealed class MetricQuery
{
    public string? MetricName { get; init; }
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }
    public int? Limit { get; init; }
    public IReadOnlyDictionary<string, string>? TagFilters { get; init; }
}
