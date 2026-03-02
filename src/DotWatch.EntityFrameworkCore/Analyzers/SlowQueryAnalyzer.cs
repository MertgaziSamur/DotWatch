using DotWatch.Core.Abstractions;
using DotWatch.Core.Configuration;
using DotWatch.Core.Models;
using DotWatch.EntityFrameworkCore.Monitoring;

namespace DotWatch.EntityFrameworkCore.Analyzers;

public sealed class SlowQueryAnalyzer : IDiagnosticDetector
{
    public string Name => "SlowQueryAnalyzer";

    private readonly QueryTracker _tracker;
    private readonly DatabaseOptions _options;
    private DateTimeOffset _lastAnalysis = DateTimeOffset.MinValue;

    public SlowQueryAnalyzer(QueryTracker tracker, DatabaseOptions? options = null)
    {
        _tracker = tracker;
        _options = options ?? new DatabaseOptions();
    }

    public Task<IReadOnlyList<DiagnosticEvent>> AnalyzeAsync(CancellationToken cancellationToken = default)
    {
        var events = new List<DiagnosticEvent>();

        var slowQueries = _tracker.RecentQueries
            .Where(q => q.Timestamp > _lastAnalysis && q.IsSlowQuery)
            .ToList();

        _lastAnalysis = DateTimeOffset.UtcNow;

        foreach (var query in slowQueries)
        {
            events.Add(new DiagnosticEvent
            {
                DetectorName = Name,
                Message = $"Slow query detected ({query.Duration.TotalMilliseconds:F0}ms): {Truncate(query.CommandText, 120)}",
                Severity = query.Duration >= _options.SlowQueryThreshold * 5
                    ? DiagnosticSeverity.Critical
                    : DiagnosticSeverity.Warning,
                Timestamp = query.Timestamp,
                Details = new Dictionary<string, object>
                {
                    ["duration_ms"] = query.Duration.TotalMilliseconds,
                    ["command_text"] = query.CommandText,
                    ["parameter_count"] = query.ParameterCount,
                    ["threshold_ms"] = _options.SlowQueryThreshold.TotalMilliseconds
                }
            });
        }

        return Task.FromResult<IReadOnlyList<DiagnosticEvent>>(events);
    }

    private static string Truncate(string text, int maxLength)
        => text.Length <= maxLength ? text : text[..maxLength] + "...";
}
