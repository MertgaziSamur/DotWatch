using DotWatch.Core.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace DotWatch.Exporter.Prometheus;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDotWatchPrometheus(
        this IServiceCollection services,
        Action<PrometheusExporterOptions>? configure = null)
    {
        var options = new PrometheusExporterOptions();
        configure?.Invoke(options);

        services.AddSingleton(options);
        services.AddSingleton<PrometheusMetricBridge>();
        services.AddSingleton<IMetricReporter>(sp => sp.GetRequiredService<PrometheusMetricBridge>());

        return services;
    }
}
