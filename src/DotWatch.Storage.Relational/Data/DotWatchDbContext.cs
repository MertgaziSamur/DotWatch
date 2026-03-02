using DotWatch.Storage.Relational.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace DotWatch.Storage.Relational.Data;

public sealed class DotWatchDbContext : DbContext
{
    public DbSet<MetricEntity> Metrics => Set<MetricEntity>();
    public DbSet<DiagnosticEventEntity> DiagnosticEvents => Set<DiagnosticEventEntity>();

    public DotWatchDbContext(DbContextOptions<DotWatchDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MetricEntity>(entity =>
        {
            entity.ToTable("DotWatchMetrics");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Name);
            entity.HasIndex(e => e.TimestampTicks);
            entity.HasIndex(e => new { e.Name, e.TimestampTicks });
        });

        modelBuilder.Entity<DiagnosticEventEntity>(entity =>
        {
            entity.ToTable("DotWatchEvents");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.DetectorName);
            entity.HasIndex(e => e.TimestampTicks);
            entity.HasIndex(e => e.Severity);
        });
    }
}
