using DotWatch.Core.Abstractions;
using DotWatch.Core.Configuration;
using DotWatch.EntityFrameworkCore.Analyzers;
using DotWatch.EntityFrameworkCore.Interceptors;
using DotWatch.EntityFrameworkCore.Monitoring;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DotWatch.EntityFrameworkCore;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDotWatchEntityFramework(
        this IServiceCollection services,
        Action<DatabaseOptions>? configure = null)
    {
        var options = new DatabaseOptions();
        configure?.Invoke(options);

        services.TryAddSingleton(options);

        services.TryAddSingleton<QueryTracker>(sp => new QueryTracker(options));
        services.AddSingleton<IMetricCollector>(sp => sp.GetRequiredService<QueryTracker>());

        services.TryAddSingleton(sp => new DotWatchDbCommandInterceptor(
            sp.GetRequiredService<QueryTracker>(), options));

        services.AddSingleton<IDiagnosticDetector>(sp =>
            new SlowQueryAnalyzer(sp.GetRequiredService<QueryTracker>(), options));

        if (options.EnableNPlusOneDetection)
        {
            services.AddSingleton<IDiagnosticDetector>(sp =>
                new QueryFrequencyAnalyzer(sp.GetRequiredService<QueryTracker>(), options));
        }

        services.AddSingleton<ConnectionPoolMonitor>();
        services.AddSingleton<IMetricCollector>(sp => sp.GetRequiredService<ConnectionPoolMonitor>());

        return services;
    }
}
