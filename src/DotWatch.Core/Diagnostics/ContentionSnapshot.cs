namespace DotWatch.Core.Diagnostics;

internal sealed class ContentionSnapshot
{
    public long TotalContentionCount { get; init; }
    public double TotalContentionDurationMs { get; init; }
    public double MaxContentionDurationMs { get; init; }
}
