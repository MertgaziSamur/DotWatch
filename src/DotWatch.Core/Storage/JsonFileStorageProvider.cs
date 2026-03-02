using System.Text.Json;
using System.Text.Json.Serialization;
using DotWatch.Core.Abstractions;
using DotWatch.Core.Models;

namespace DotWatch.Core.Storage;

public sealed class JsonFileStorageProvider : IStorageProvider, IAsyncDisposable
{
    private readonly string _outputPath;
    private readonly InMemoryRingBufferStorage _innerStorage;
    private readonly TimeSpan _flushInterval;
    private readonly Timer _flushTimer;
    private readonly SemaphoreSlim _flushLock = new(1, 1);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    public JsonFileStorageProvider(string outputPath, TimeSpan? flushInterval = null, int bufferCapacity = 10_000)
    {
        _outputPath = outputPath;
        _innerStorage = new InMemoryRingBufferStorage(bufferCapacity);
        _flushInterval = flushInterval ?? TimeSpan.FromSeconds(30);
        _flushTimer = new Timer(_ => _ = FlushAsync(), null, _flushInterval, _flushInterval);

        var dir = Path.GetDirectoryName(_outputPath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);
    }

    public async Task StoreAsync(IEnumerable<MetricSnapshot> snapshots, CancellationToken cancellationToken = default)
    {
        await _innerStorage.StoreAsync(snapshots, cancellationToken);
    }

    public Task<IReadOnlyList<MetricSnapshot>> QueryAsync(MetricQuery query, CancellationToken cancellationToken = default)
    {
        return _innerStorage.QueryAsync(query, cancellationToken);
    }

    public async Task StoreEventAsync(DiagnosticEvent diagnosticEvent, CancellationToken cancellationToken = default)
    {
        await _innerStorage.StoreEventAsync(diagnosticEvent, cancellationToken);
    }

    public Task<IReadOnlyList<DiagnosticEvent>> GetEventsAsync(int count = 50, CancellationToken cancellationToken = default)
    {
        return _innerStorage.GetEventsAsync(count, cancellationToken);
    }

    public async Task FlushAsync()
    {
        await _flushLock.WaitAsync();
        try
        {
            var metrics = await _innerStorage.QueryAsync(new MetricQuery());
            var events = await _innerStorage.GetEventsAsync(1000);

            var export = new
            {
                ExportedAt = DateTimeOffset.UtcNow,
                Metrics = metrics,
                Events = events
            };

            var json = JsonSerializer.Serialize(export, JsonOptions);
            await File.WriteAllTextAsync(_outputPath, json);
        }
        finally
        {
            _flushLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _flushTimer.DisposeAsync();
        await FlushAsync();
        _flushLock.Dispose();
    }
}
