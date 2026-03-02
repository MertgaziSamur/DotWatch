using DotWatch.Core.Models;
using Elastic.Clients.Elasticsearch;
using Elastic.Clients.Elasticsearch.Core.Bulk;
using Microsoft.Extensions.Logging;

namespace DotWatch.Exporter.Elasticsearch;

/// <summary>
/// Indexes DiagnosticEvents into Elasticsearch daily indices.
/// </summary>
internal sealed class ElasticsearchEventSink
{
    private readonly ElasticsearchClient _client;
    private readonly ElasticsearchExporterOptions _options;
    private readonly ILogger<ElasticsearchEventSink> _logger;

    public ElasticsearchEventSink(
        ElasticsearchClient client,
        ElasticsearchExporterOptions options,
        ILogger<ElasticsearchEventSink> logger)
    {
        _client = client;
        _options = options;
        _logger = logger;
    }

    public async Task IndexEventsAsync(IReadOnlyList<DiagnosticEvent> events, CancellationToken cancellationToken = default)
    {
        if (events.Count == 0 || !_options.EnableEventIndexing) return;

        var documents = events.Select(e => new EventDocument
        {
            Timestamp = e.Timestamp,
            DetectorName = e.DetectorName,
            Message = e.Message,
            Severity = e.Severity.ToString(),
            Details = new Dictionary<string, object>(e.Details)
        }).ToList();

        var indexName = $"{_options.IndexPrefix}-events-{DateTime.UtcNow:yyyy.MM.dd}";

        var bulkRequest = new BulkRequest
        {
            Operations = new List<IBulkOperation>(
                documents.Select(d => (IBulkOperation)new BulkIndexOperation<EventDocument>(d) { Index = indexName }))
        };

        var response = await _client.BulkAsync(bulkRequest, cancellationToken);

        if (response.Errors)
        {
            _logger.LogWarning("DotWatch ES event indexing had errors. {Count} items had failures", 
                response.ItemsWithErrors.Count());
        }
    }
}

internal sealed class EventDocument
{
    public DateTimeOffset Timestamp { get; init; }
    public string DetectorName { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public string Severity { get; init; } = string.Empty;
    public IDictionary<string, object> Details { get; init; } = new Dictionary<string, object>();
}
