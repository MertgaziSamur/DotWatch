using System.Collections.Concurrent;
using System.Text.Json;
using DotWatch.Core.Abstractions;
using DotWatch.Core.Models;
using DotWatch.Storage.Relational.Data;
using DotWatch.Storage.Relational.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DotWatch.Storage.Relational;

public sealed class RelationalStorageProvider : IStorageProvider, IAsyncDisposable
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RelationalStorageOptions _options;
    private readonly ConcurrentQueue<MetricEntity> _metricBuffer = new();
    private readonly ConcurrentQueue<DiagnosticEventEntity> _eventBuffer = new();
    private readonly Timer _flushTimer;
    private readonly SemaphoreSlim _flushLock = new(1, 1);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false
    };

    public RelationalStorageProvider(IServiceScopeFactory scopeFactory, RelationalStorageOptions options)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _flushTimer = new Timer(_ => _ = FlushAsync(), null, options.FlushInterval, options.FlushInterval);
    }

    public Task StoreAsync(IEnumerable<MetricSnapshot> snapshots, CancellationToken cancellationToken = default)
    {
        foreach (var snapshot in snapshots)
        {
            _metricBuffer.Enqueue(new MetricEntity
            {
                Name = snapshot.Name,
                Value = snapshot.Value,
                Unit = snapshot.Unit,
                Type = snapshot.Type.ToString(),
                TimestampTicks = snapshot.Timestamp.UtcTicks,
                Tags = snapshot.Tags.Count > 0 ? JsonSerializer.Serialize(snapshot.Tags, JsonOptions) : null
            });
        }

        if (_metricBuffer.Count >= _options.BatchSize)
            _ = FlushAsync();

        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<MetricSnapshot>> QueryAsync(MetricQuery query, CancellationToken cancellationToken = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DotWatchDbContext>();

        IQueryable<MetricEntity> q = db.Metrics.AsNoTracking();

        if (query.MetricName is not null)
            q = q.Where(m => m.Name == query.MetricName);
        if (query.From.HasValue)
        {
            var fromTicks = query.From.Value.UtcTicks;
            q = q.Where(m => m.TimestampTicks >= fromTicks);
        }
        if (query.To.HasValue)
        {
            var toTicks = query.To.Value.UtcTicks;
            q = q.Where(m => m.TimestampTicks <= toTicks);
        }

        q = q.OrderByDescending(m => m.TimestampTicks);

        if (query.Limit.HasValue)
            q = q.Take(query.Limit.Value);

        var entities = await q.ToListAsync(cancellationToken);

        return entities.Select(e => new MetricSnapshot
        {
            Name = e.Name,
            Value = e.Value,
            Unit = e.Unit,
            Type = Enum.TryParse<MetricType>(e.Type, out var t) ? t : MetricType.Gauge,
            Timestamp = new DateTimeOffset(e.TimestampTicks, TimeSpan.Zero),
            Tags = e.Tags is not null
                ? JsonSerializer.Deserialize<Dictionary<string, string>>(e.Tags) ?? new()
                : new()
        }).ToList();
    }

    public Task StoreEventAsync(DiagnosticEvent diagnosticEvent, CancellationToken cancellationToken = default)
    {
        _eventBuffer.Enqueue(new DiagnosticEventEntity
        {
            DetectorName = diagnosticEvent.DetectorName,
            Message = diagnosticEvent.Message,
            Severity = diagnosticEvent.Severity.ToString(),
            TimestampTicks = diagnosticEvent.Timestamp.UtcTicks,
            Details = diagnosticEvent.Details.Count > 0
                ? JsonSerializer.Serialize(diagnosticEvent.Details, JsonOptions)
                : null
        });

        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<DiagnosticEvent>> GetEventsAsync(int count = 50, CancellationToken cancellationToken = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DotWatchDbContext>();

        var entities = await db.DiagnosticEvents
            .AsNoTracking()
            .OrderByDescending(e => e.TimestampTicks)
            .Take(count)
            .ToListAsync(cancellationToken);

        return entities.Select(e => new DiagnosticEvent
        {
            DetectorName = e.DetectorName,
            Message = e.Message,
            Severity = Enum.TryParse<DiagnosticSeverity>(e.Severity, out var s) ? s : DiagnosticSeverity.Info,
            Timestamp = new DateTimeOffset(e.TimestampTicks, TimeSpan.Zero),
            Details = e.Details is not null
                ? JsonSerializer.Deserialize<Dictionary<string, object>>(e.Details) ?? new()
                : new()
        }).ToList();
    }

    public async Task FlushAsync()
    {
        if (!await _flushLock.WaitAsync(0))
            return;

        try
        {
            var metrics = new List<MetricEntity>();
            while (_metricBuffer.TryDequeue(out var m))
                metrics.Add(m);

            var events = new List<DiagnosticEventEntity>();
            while (_eventBuffer.TryDequeue(out var e))
                events.Add(e);

            if (metrics.Count == 0 && events.Count == 0)
                return;

            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<DotWatchDbContext>();

            if (metrics.Count > 0)
                db.Metrics.AddRange(metrics);

            if (events.Count > 0)
                db.DiagnosticEvents.AddRange(events);

            await db.SaveChangesAsync();
        }
        finally
        {
            _flushLock.Release();
        }
    }

    public async Task CleanupOldDataAsync(CancellationToken cancellationToken = default)
    {
        var cutoffTicks = DateTimeOffset.UtcNow.AddDays(-_options.RetentionDays).UtcTicks;

        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DotWatchDbContext>();

        var oldMetrics = await db.Metrics.Where(m => m.TimestampTicks < cutoffTicks).ToListAsync(cancellationToken);
        if (oldMetrics.Count > 0)
        {
            db.Metrics.RemoveRange(oldMetrics);
        }

        var oldEvents = await db.DiagnosticEvents.Where(e => e.TimestampTicks < cutoffTicks).ToListAsync(cancellationToken);
        if (oldEvents.Count > 0)
        {
            db.DiagnosticEvents.RemoveRange(oldEvents);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await _flushTimer.DisposeAsync();
        await FlushAsync();
        _flushLock.Dispose();
    }
}
