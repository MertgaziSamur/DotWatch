using DotWatch.Core.Models;
using Elastic.Clients.Elasticsearch;
using Elastic.Clients.Elasticsearch.Core.Bulk;
using Microsoft.Extensions.Logging;

namespace DotWatch.Exporter.Elasticsearch;

/// <summary>
/// Indexes MetricSnapshot summaries into Elasticsearch daily indices.
/// </summary>
internal sealed class ElasticsearchMetricSink
{
    private readonly ElasticsearchClient _client;
    private readonly ElasticsearchExporterOptions _options;
    private readonly ILogger<ElasticsearchMetricSink> _logger;

    public ElasticsearchMetricSink(
        ElasticsearchClient client,
        ElasticsearchExporterOptions options,
        ILogger<ElasticsearchMetricSink> logger)
    {
        _client = client;
        _options = options;
        _logger = logger;
    }

    public async Task IndexMetricsAsync(IReadOnlyList<MetricSnapshot> snapshots, CancellationToken cancellationToken = default)
    {
        if (snapshots.Count == 0 || !_options.EnableMetricIndexing) return;

        var documents = snapshots.Select(s => new MetricDocument
        {
            Timestamp = s.Timestamp,
            Name = s.Name,
            Value = s.Value,
            Unit = s.Unit,
            Type = s.Type.ToString(),
            Tags = new Dictionary<string, string>(s.Tags)
        }).ToList();

        var indexName = $"{_options.IndexPrefix}-metrics-{DateTime.UtcNow:yyyy.MM.dd}";

        var bulkRequest = new BulkRequest
        {
            Operations = new List<IBulkOperation>(
                documents.Select(d => (IBulkOperation)new BulkIndexOperation<MetricDocument>(d) { Index = indexName }))
        };

        var response = await _client.BulkAsync(bulkRequest, cancellationToken);

        if (response.Errors)
        {
            _logger.LogWarning("DotWatch ES metric indexing had errors. {Count} items had failures",
                response.ItemsWithErrors.Count());
        }
    }
}

internal sealed class MetricDocument
{
    public DateTimeOffset Timestamp { get; init; }
    public string Name { get; init; } = string.Empty;
    public double Value { get; init; }
    public string Unit { get; init; } = string.Empty;
    public string Type { get; init; } = string.Empty;
    public IDictionary<string, string> Tags { get; init; } = new Dictionary<string, string>();
}
