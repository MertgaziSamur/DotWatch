using System.Text.Json;
using System.Text.Json.Serialization;
using DotWatch.Core.Abstractions;
using DotWatch.Core.Models;

namespace DotWatch.Core.Reporters;

public sealed class JsonReporter : IMetricReporter
{
    private readonly TextWriter _writer;
    private readonly bool _ownsWriter;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    public JsonReporter(TextWriter? writer = null)
    {
        if (writer is not null)
        {
            _writer = writer;
            _ownsWriter = false;
        }
        else
        {
            _writer = Console.Out;
            _ownsWriter = false;
        }
    }

    public JsonReporter(string filePath)
    {
        var dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        _writer = new StreamWriter(filePath, append: true);
        _ownsWriter = true;
    }

    public async Task ReportAsync(IReadOnlyList<MetricSnapshot> snapshots, IReadOnlyList<DiagnosticEvent> events,
        CancellationToken cancellationToken = default)
    {
        var report = new
        {
            Timestamp = DateTimeOffset.UtcNow,
            Metrics = snapshots,
            Events = events
        };

        var json = JsonSerializer.Serialize(report, JsonOptions);
        await _writer.WriteLineAsync(json);

        if (_ownsWriter)
            await _writer.FlushAsync();
    }
}
