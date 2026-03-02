using DotWatch.Core.Abstractions;
using DotWatch.Core.Configuration;
using DotWatch.Core.Models;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DotWatch.AspNetCore;

public sealed class DotWatchHostedService : BackgroundService
{
    private readonly IEnumerable<IMetricCollector> _collectors;
    private readonly IEnumerable<IDiagnosticDetector> _detectors;
    private readonly IEnumerable<IMetricReporter> _reporters;
    private readonly IStorageProvider _storage;
    private readonly DotWatchOptions _options;
    private readonly ILogger<DotWatchHostedService> _logger;

    public DotWatchHostedService(
        IEnumerable<IMetricCollector> collectors,
        IEnumerable<IDiagnosticDetector> detectors,
        IEnumerable<IMetricReporter> reporters,
        IStorageProvider storage,
        IOptions<DotWatchOptions> options,
        ILogger<DotWatchHostedService> logger)
    {
        _collectors = collectors;
        _detectors = detectors;
        _reporters = reporters;
        _storage = storage;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("DotWatch monitoring started. Collection interval: {Interval}",
            _options.CollectionInterval);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var allMetrics = new List<MetricSnapshot>();
                var allEvents = new List<DiagnosticEvent>();

                foreach (var collector in _collectors)
                {
                    try
                    {
                        var metrics = await collector.CollectAsync(stoppingToken);
                        allMetrics.AddRange(metrics);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error collecting metrics from {Collector}", collector.Name);
                    }
                }

                foreach (var detector in _detectors)
                {
                    try
                    {
                        var events = await detector.AnalyzeAsync(stoppingToken);
                        allEvents.AddRange(events);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error analyzing diagnostics from {Detector}", detector.Name);
                    }
                }

                allEvents.AddRange(CheckThresholds(allMetrics));

                await _storage.StoreAsync(allMetrics, stoppingToken);
                foreach (var evt in allEvents)
                {
                    await _storage.StoreEventAsync(evt, stoppingToken);
                }

                foreach (var reporter in _reporters)
                {
                    try
                    {
                        await reporter.ReportAsync(allMetrics, allEvents, stoppingToken);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error reporting metrics via {Reporter}",
                            reporter.GetType().Name);
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled error in DotWatch collection loop");
            }

            try
            {
                await Task.Delay(_options.CollectionInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        _logger.LogInformation("DotWatch monitoring stopped");
    }

    private List<DiagnosticEvent> CheckThresholds(List<MetricSnapshot> metrics)
    {
        var events = new List<DiagnosticEvent>();

        if (_options.CpuThreshold is not null)
        {
            var cpuMetric = metrics.FirstOrDefault(m => m.Name == "cpu.usage_percent");
            if (cpuMetric is not null)
            {
                if (cpuMetric.Value >= _options.CpuThreshold.CriticalPercent)
                {
                    events.Add(new DiagnosticEvent
                    {
                        DetectorName = "ThresholdAlert",
                        Message = $"CPU usage is critically high: {cpuMetric.Value}% (threshold: {_options.CpuThreshold.CriticalPercent}%)",
                        Severity = DiagnosticSeverity.Critical
                    });
                }
                else if (cpuMetric.Value >= _options.CpuThreshold.WarningPercent)
                {
                    events.Add(new DiagnosticEvent
                    {
                        DetectorName = "ThresholdAlert",
                        Message = $"CPU usage is high: {cpuMetric.Value}% (threshold: {_options.CpuThreshold.WarningPercent}%)",
                        Severity = DiagnosticSeverity.Warning
                    });
                }
            }
        }

        if (_options.MemoryThreshold is not null)
        {
            var memMetric = metrics.FirstOrDefault(m => m.Name == "memory.working_set_mb");
            if (memMetric is not null)
            {
                if (memMetric.Value >= _options.MemoryThreshold.CriticalMegabytes)
                {
                    events.Add(new DiagnosticEvent
                    {
                        DetectorName = "ThresholdAlert",
                        Message = $"Memory usage is critically high: {memMetric.Value}MB (threshold: {_options.MemoryThreshold.CriticalMegabytes}MB)",
                        Severity = DiagnosticSeverity.Critical
                    });
                }
                else if (memMetric.Value >= _options.MemoryThreshold.WarningMegabytes)
                {
                    events.Add(new DiagnosticEvent
                    {
                        DetectorName = "ThresholdAlert",
                        Message = $"Memory usage is high: {memMetric.Value}MB (threshold: {_options.MemoryThreshold.WarningMegabytes}MB)",
                        Severity = DiagnosticSeverity.Warning
                    });
                }
            }
        }

        return events;
    }
}
