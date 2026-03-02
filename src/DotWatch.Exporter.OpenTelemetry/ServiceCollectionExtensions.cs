using DotWatch.Core.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
using OpenTelemetry.Exporter;

namespace DotWatch.Exporter.OpenTelemetry;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDotWatchOpenTelemetry(
        this IServiceCollection services,
        Action<OtlpExporterOptions>? configure = null)
    {
        var options = new OtlpExporterOptions();
        configure?.Invoke(options);

        services.AddSingleton(options);
        services.AddSingleton<OtlpMetricBridge>();
        services.AddSingleton<IMetricReporter>(sp => sp.GetRequiredService<OtlpMetricBridge>());

        services.AddOpenTelemetry()
            .WithMetrics(metrics =>
            {
                metrics.AddMeter(OtlpMetricBridge.MeterName);
                metrics.AddOtlpExporter((otlpOptions, readerOptions) =>
                {
                    otlpOptions.Endpoint = new Uri(options.Endpoint);
                    otlpOptions.Protocol = options.Protocol == OtlpProtocol.Grpc
                        ? OtlpExportProtocol.Grpc
                        : OtlpExportProtocol.HttpProtobuf;

                    if (options.Headers.Count > 0)
                        otlpOptions.Headers = string.Join(",", options.Headers.Select(h => $"{h.Key}={h.Value}"));

                    readerOptions.PeriodicExportingMetricReaderOptions.ExportIntervalMilliseconds =
                        (int)options.ExportInterval.TotalMilliseconds;
                });
            });

        return services;
    }
}
