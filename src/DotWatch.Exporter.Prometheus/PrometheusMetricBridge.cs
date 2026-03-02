using System.Collections.Concurrent;
using DotWatch.Core.Abstractions;
using DotWatch.Core.Models;
using Prometheus;

namespace DotWatch.Exporter.Prometheus;

/// <summary>
/// Bridges DotWatch metrics to Prometheus gauges and counters.
/// Implements IMetricReporter so it updates on each collection cycle.
/// </summary>
public sealed class PrometheusMetricBridge : IMetricReporter
{
    private readonly PrometheusExporterOptions _options;
    private readonly ConcurrentDictionary<string, Gauge> _gauges = new();
    private readonly ConcurrentDictionary<string, Counter> _counters = new();
    private readonly Counter _diagnosticEventsTotal;

    public PrometheusMetricBridge(PrometheusExporterOptions options)
    {
        _options = options;
        _diagnosticEventsTotal = Metrics.CreateCounter(
            $"{_options.MetricPrefix}_diagnostic_events_total",
            "Total diagnostic events detected",
            new CounterConfiguration { LabelNames = ["detector", "severity"] });
    }

    public Task ReportAsync(IReadOnlyList<MetricSnapshot> snapshots, IReadOnlyList<DiagnosticEvent> events,
        CancellationToken cancellationToken = default)
    {
        foreach (var snapshot in snapshots)
        {
            var prometheusName = ToPrometheusName(snapshot.Name);

            if (snapshot.Type == MetricType.Counter)
            {
                var counter = _counters.GetOrAdd(prometheusName, name =>
                    Metrics.CreateCounter(name, $"DotWatch metric: {snapshot.Name}"));

                var delta = snapshot.Value - counter.Value;
                if (delta > 0)
                    counter.Inc(delta);
            }
            else
            {
                var gauge = _gauges.GetOrAdd(prometheusName, name =>
                    Metrics.CreateGauge(name, $"DotWatch metric: {snapshot.Name}"));
                gauge.Set(snapshot.Value);
            }
        }

        foreach (var evt in events)
        {
            _diagnosticEventsTotal
                .WithLabels(evt.DetectorName, evt.Severity.ToString())
                .Inc();
        }

        return Task.CompletedTask;
    }

    private string ToPrometheusName(string dotWatchName)
    {
        return $"{_options.MetricPrefix}_{dotWatchName.Replace('.', '_').Replace('-', '_')}";
    }
}
