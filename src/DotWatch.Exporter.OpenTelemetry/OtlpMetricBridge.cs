using System.Collections.Concurrent;
using System.Diagnostics.Metrics;
using DotWatch.Core.Abstractions;
using DotWatch.Core.Models;

namespace DotWatch.Exporter.OpenTelemetry;

/// <summary>
/// Bridges DotWatch metrics to OpenTelemetry instruments via System.Diagnostics.Metrics.Meter.
/// The OTel SDK periodically exports the meter data using the configured exporter.
/// </summary>
public sealed class OtlpMetricBridge : IMetricReporter, IDisposable
{
    public const string MeterName = "DotWatch.Metrics";

    private readonly Meter _meter;
    private readonly ConcurrentDictionary<string, double> _latestValues = new();
    private readonly ConcurrentDictionary<string, ObservableGauge<double>> _gauges = new();
    private readonly ConcurrentDictionary<string, Counter<double>> _counters = new();

    public OtlpMetricBridge()
    {
        _meter = new Meter(MeterName, "1.0.0");
    }

    public Task ReportAsync(IReadOnlyList<MetricSnapshot> snapshots, IReadOnlyList<DiagnosticEvent> events,
        CancellationToken cancellationToken = default)
    {
        foreach (var snapshot in snapshots)
        {
            var instrumentName = ToOtlpName(snapshot.Name);

            if (snapshot.Type == MetricType.Counter)
            {
                var counter = _counters.GetOrAdd(instrumentName, name =>
                    _meter.CreateCounter<double>(name, snapshot.Unit, $"DotWatch: {snapshot.Name}"));

                var prev = _latestValues.GetOrAdd(instrumentName, 0);
                var delta = snapshot.Value - prev;
                if (delta > 0)
                    counter.Add(delta);
                _latestValues[instrumentName] = snapshot.Value;
            }
            else
            {
                _latestValues[instrumentName] = snapshot.Value;
                _gauges.GetOrAdd(instrumentName, name =>
                    _meter.CreateObservableGauge(name,
                        () => _latestValues.TryGetValue(name, out var v) ? v : 0,
                        snapshot.Unit,
                        $"DotWatch: {snapshot.Name}"));
            }
        }

        return Task.CompletedTask;
    }

    private static string ToOtlpName(string dotWatchName)
    {
        return $"dotwatch.{dotWatchName.Replace('_', '.')}";
    }

    public void Dispose() => _meter.Dispose();
}
