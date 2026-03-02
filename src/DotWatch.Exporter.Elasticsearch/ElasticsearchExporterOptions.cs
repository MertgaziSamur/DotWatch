namespace DotWatch.Exporter.Elasticsearch;

public sealed class ElasticsearchExporterOptions
{
    public string[] NodeUrls { get; set; } = ["http://localhost:9200"];
    public string IndexPrefix { get; set; } = "dotwatch";
    public bool EnableMetricIndexing { get; set; } = true;
    public bool EnableEventIndexing { get; set; } = true;
    public string? ApiKey { get; set; }
    public string? Username { get; set; }
    public string? Password { get; set; }
}
