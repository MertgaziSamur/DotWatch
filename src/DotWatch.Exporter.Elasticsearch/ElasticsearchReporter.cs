using DotWatch.Core.Abstractions;
using DotWatch.Core.Models;

namespace DotWatch.Exporter.Elasticsearch;

/// <summary>
/// IMetricReporter implementation that delegates to ElasticsearchEventSink and ElasticsearchMetricSink.
/// </summary>
public sealed class ElasticsearchReporter : IMetricReporter
{
    private readonly ElasticsearchEventSink _eventSink;
    private readonly ElasticsearchMetricSink _metricSink;

    internal ElasticsearchReporter(ElasticsearchEventSink eventSink, ElasticsearchMetricSink metricSink)
    {
        _eventSink = eventSink;
        _metricSink = metricSink;
    }

    public async Task ReportAsync(IReadOnlyList<MetricSnapshot> snapshots, IReadOnlyList<DiagnosticEvent> events,
        CancellationToken cancellationToken = default)
    {
        await Task.WhenAll(
            _metricSink.IndexMetricsAsync(snapshots, cancellationToken),
            _eventSink.IndexEventsAsync(events, cancellationToken));
    }
}
