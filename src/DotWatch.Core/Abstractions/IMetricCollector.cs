using DotWatch.Core.Models;

namespace DotWatch.Core.Abstractions;

public interface IMetricCollector
{
    string Name { get; }
    Task<IReadOnlyList<MetricSnapshot>> CollectAsync(CancellationToken cancellationToken = default);
}
