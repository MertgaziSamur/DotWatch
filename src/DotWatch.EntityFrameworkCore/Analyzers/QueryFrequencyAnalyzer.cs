using DotWatch.Core.Abstractions;
using DotWatch.Core.Configuration;
using DotWatch.Core.Models;
using DotWatch.EntityFrameworkCore.Monitoring;

namespace DotWatch.EntityFrameworkCore.Analyzers;

/// <summary>
/// Detects N+1 query patterns by looking for the same (or similar) query
/// executed many times within a short time window.
/// </summary>
public sealed class QueryFrequencyAnalyzer : IDiagnosticDetector
{
    public string Name => "QueryFrequencyAnalyzer";

    private readonly QueryTracker _tracker;
    private readonly DatabaseOptions _options;

    public QueryFrequencyAnalyzer(QueryTracker tracker, DatabaseOptions? options = null)
    {
        _tracker = tracker;
        _options = options ?? new DatabaseOptions();
    }

    public Task<IReadOnlyList<DiagnosticEvent>> AnalyzeAsync(CancellationToken cancellationToken = default)
    {
        var events = new List<DiagnosticEvent>();

        if (!_options.EnableNPlusOneDetection)
            return Task.FromResult<IReadOnlyList<DiagnosticEvent>>(events);

        var windowStart = DateTimeOffset.UtcNow - _options.NPlusOneWindowDuration;

        var recentQueries = _tracker.RecentQueries
            .Where(q => q.Timestamp >= windowStart)
            .ToList();

        var groups = recentQueries
            .GroupBy(q => NormalizeQuery(q.CommandText))
            .Where(g => g.Count() >= _options.NPlusOneThreshold);

        foreach (var group in groups)
        {
            var count = group.Count();
            var totalDuration = group.Sum(q => q.Duration.TotalMilliseconds);

            events.Add(new DiagnosticEvent
            {
                DetectorName = Name,
                Message = $"Potential N+1 query detected: \"{Truncate(group.Key, 80)}\" executed {count} times in {_options.NPlusOneWindowDuration.TotalSeconds}s (total: {totalDuration:F0}ms)",
                Severity = count >= _options.NPlusOneThreshold * 3
                    ? DiagnosticSeverity.Critical
                    : DiagnosticSeverity.Warning,
                Details = new Dictionary<string, object>
                {
                    ["query_pattern"] = group.Key,
                    ["execution_count"] = count,
                    ["total_duration_ms"] = totalDuration,
                    ["window_seconds"] = _options.NPlusOneWindowDuration.TotalSeconds,
                    ["threshold"] = _options.NPlusOneThreshold
                }
            });
        }

        return Task.FromResult<IReadOnlyList<DiagnosticEvent>>(events);
    }

    private static string NormalizeQuery(string query)
    {
        var normalized = query.Trim();

        normalized = System.Text.RegularExpressions.Regex.Replace(
            normalized, @"@p\d+|:p\d+|\$\d+|\?", "?");

        normalized = System.Text.RegularExpressions.Regex.Replace(
            normalized, @"\s+", " ");

        return normalized;
    }

    private static string Truncate(string text, int maxLength)
        => text.Length <= maxLength ? text : text[..maxLength] + "...";
}
