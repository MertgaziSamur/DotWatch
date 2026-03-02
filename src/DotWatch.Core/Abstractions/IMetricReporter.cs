using DotWatch.Core.Models;

namespace DotWatch.Core.Abstractions;

public interface IMetricReporter
{
    Task ReportAsync(IReadOnlyList<MetricSnapshot> snapshots, IReadOnlyList<DiagnosticEvent> events, CancellationToken cancellationToken = default);
}
