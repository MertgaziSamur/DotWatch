using DotWatch.Core.Models;
using DotWatch.Storage.Relational;
using DotWatch.Storage.Relational.Data;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DotWatch.Storage.Relational.Tests;

public class RelationalStorageProviderTests : IAsyncDisposable
{
    private readonly ServiceProvider _serviceProvider;
    private readonly RelationalStorageProvider _storage;

    public RelationalStorageProviderTests()
    {
        var services = new ServiceCollection();
        var dbName = $"dotwatch_test_{Guid.NewGuid():N}.db";

        services.AddDbContext<DotWatchDbContext>(opt => opt.UseSqlite($"Data Source={dbName}"));

        var options = new RelationalStorageOptions
        {
            ConnectionString = $"Data Source={dbName}",
            DatabaseType = DatabaseType.Sqlite,
            RetentionDays = 1,
            BatchSize = 10,
            FlushInterval = TimeSpan.FromMinutes(10)
        };
        services.AddSingleton(options);

        _serviceProvider = services.BuildServiceProvider();

        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DotWatchDbContext>();
        db.Database.EnsureCreated();

        _storage = new RelationalStorageProvider(
            _serviceProvider.GetRequiredService<IServiceScopeFactory>(), options);
    }

    [Fact]
    public async Task StoreAndQuery_ShouldPersistMetrics()
    {
        var snapshots = new List<MetricSnapshot>
        {
            new()
            {
                Name = "test.metric",
                Value = 42.5,
                Unit = "units",
                Type = MetricType.Gauge,
                Tags = new Dictionary<string, string> { ["env"] = "test" }
            }
        };

        await _storage.StoreAsync(snapshots);
        await _storage.FlushAsync();

        var results = await _storage.QueryAsync(new MetricQuery { MetricName = "test.metric" });
        results.Should().HaveCount(1);
        results[0].Name.Should().Be("test.metric");
        results[0].Value.Should().Be(42.5);
        results[0].Tags.Should().ContainKey("env");
    }

    [Fact]
    public async Task StoreAndGetEvents_ShouldPersistEvents()
    {
        var evt = new DiagnosticEvent
        {
            DetectorName = "TestDetector",
            Message = "Test event",
            Severity = DiagnosticSeverity.Warning,
            Details = new Dictionary<string, object> { ["key"] = "value" }
        };

        await _storage.StoreEventAsync(evt);
        await _storage.FlushAsync();

        var events = await _storage.GetEventsAsync(10);
        events.Should().HaveCount(1);
        events[0].DetectorName.Should().Be("TestDetector");
        events[0].Severity.Should().Be(DiagnosticSeverity.Warning);
    }

    [Fact]
    public async Task QueryAsync_WithDateFilter_ShouldFilterCorrectly()
    {
        var snapshots = new List<MetricSnapshot>
        {
            new()
            {
                Name = "filter.test",
                Value = 1,
                Unit = "u",
                Type = MetricType.Gauge,
                Timestamp = DateTimeOffset.UtcNow.AddHours(-2)
            },
            new()
            {
                Name = "filter.test",
                Value = 2,
                Unit = "u",
                Type = MetricType.Gauge,
                Timestamp = DateTimeOffset.UtcNow
            }
        };

        await _storage.StoreAsync(snapshots);
        await _storage.FlushAsync();

        var results = await _storage.QueryAsync(new MetricQuery
        {
            MetricName = "filter.test",
            From = DateTimeOffset.UtcNow.AddHours(-1)
        });

        results.Should().HaveCount(1);
        results[0].Value.Should().Be(2);
    }

    [Fact]
    public async Task QueryAsync_WithLimit_ShouldRespectLimit()
    {
        var snapshots = Enumerable.Range(0, 20).Select(i => new MetricSnapshot
        {
            Name = "limit.test",
            Value = i,
            Unit = "u",
            Type = MetricType.Gauge
        }).ToList();

        await _storage.StoreAsync(snapshots);
        await _storage.FlushAsync();

        var results = await _storage.QueryAsync(new MetricQuery
        {
            MetricName = "limit.test",
            Limit = 5
        });

        results.Should().HaveCount(5);
    }

    [Fact]
    public async Task CleanupOldDataAsync_ShouldRemoveExpiredData()
    {
        var oldSnapshot = new MetricSnapshot
        {
            Name = "cleanup.test",
            Value = 1,
            Unit = "u",
            Type = MetricType.Gauge,
            Timestamp = DateTimeOffset.UtcNow.AddDays(-5)
        };

        await _storage.StoreAsync(new[] { oldSnapshot });
        await _storage.FlushAsync();

        await _storage.CleanupOldDataAsync();

        var results = await _storage.QueryAsync(new MetricQuery { MetricName = "cleanup.test" });
        results.Should().BeEmpty();
    }

    public async ValueTask DisposeAsync()
    {
        await _storage.DisposeAsync();
        _serviceProvider.Dispose();
    }
}
