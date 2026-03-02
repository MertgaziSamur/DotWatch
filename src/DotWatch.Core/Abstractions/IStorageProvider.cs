using DotWatch.Core.Models;

namespace DotWatch.Core.Abstractions;

public interface IStorageProvider
{
    Task StoreAsync(IEnumerable<MetricSnapshot> snapshots, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MetricSnapshot>> QueryAsync(MetricQuery query, CancellationToken cancellationToken = default);
    Task StoreEventAsync(DiagnosticEvent diagnosticEvent, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DiagnosticEvent>> GetEventsAsync(int count = 50, CancellationToken cancellationToken = default);
}
