using DotWatch.Core.Abstractions;
using DotWatch.Core.Collectors;
using DotWatch.Core.Configuration;
using DotWatch.Core.Diagnostics;
using DotWatch.Core.Reporters;
using DotWatch.Core.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DotWatch.AspNetCore;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDotWatch(this IServiceCollection services, Action<DotWatchOptions>? configure = null)
    {
        var options = new DotWatchOptions();
        configure?.Invoke(options);

        services.Configure<DotWatchOptions>(opt =>
        {
            opt.CollectionInterval = options.CollectionInterval;
            opt.EnableCpuCollector = options.EnableCpuCollector;
            opt.EnableMemoryCollector = options.EnableMemoryCollector;
            opt.EnableGcCollector = options.EnableGcCollector;
            opt.EnableThreadPoolCollector = options.EnableThreadPoolCollector;
            opt.EnableProcessRuntimeCollector = options.EnableProcessRuntimeCollector;
            opt.EnableNetworkIOCollector = options.EnableNetworkIOCollector;
            opt.EnableDeadlockDetection = options.EnableDeadlockDetection;
            opt.EnableContentionMonitoring = options.EnableContentionMonitoring;
            opt.EnableExceptionTracking = options.EnableExceptionTracking;
            opt.EnableLockContentionAnalysis = options.EnableLockContentionAnalysis;
            opt.EnableAsyncDiagnostics = options.EnableAsyncDiagnostics;
            opt.CpuThreshold = options.CpuThreshold;
            opt.MemoryThreshold = options.MemoryThreshold;
            opt.Storage = options.Storage;
            opt.Reporter = options.Reporter;
        });

        // Storage
        services.TryAddSingleton<IStorageProvider>(sp =>
            new InMemoryRingBufferStorage(
                options.Storage.RingBufferCapacity,
                options.Storage.EventBufferCapacity));

        // Collectors
        if (options.EnableCpuCollector)
            services.AddSingleton<IMetricCollector, CpuCollector>();

        if (options.EnableMemoryCollector)
            services.AddSingleton<IMetricCollector, MemoryCollector>();

        if (options.EnableGcCollector)
            services.AddSingleton<IMetricCollector, GcCollector>();

        if (options.EnableThreadPoolCollector)
            services.AddSingleton<IMetricCollector, ThreadPoolCollector>();

        if (options.EnableProcessRuntimeCollector)
            services.AddSingleton<IMetricCollector, ProcessRuntimeCollector>();

        if (options.EnableNetworkIOCollector)
        {
            services.AddSingleton<NetworkIOCollector>();
            services.AddSingleton<IMetricCollector>(sp => sp.GetRequiredService<NetworkIOCollector>());
        }

        // HTTP Metrics (always enabled in ASP.NET Core)
        services.AddSingleton<HttpMetricsCollector>();
        services.AddSingleton<IMetricCollector>(sp => sp.GetRequiredService<HttpMetricsCollector>());

        // Diagnostics
        if (options.EnableDeadlockDetection)
            services.AddSingleton<IDiagnosticDetector, DeadlockDetector>();

        if (options.EnableContentionMonitoring)
        {
            services.AddSingleton<ContentionMonitor>();
            services.AddSingleton<IDiagnosticDetector>(sp => sp.GetRequiredService<ContentionMonitor>());
        }

        if (options.EnableExceptionTracking)
        {
            services.AddSingleton<ExceptionTracker>();
            services.AddSingleton<IDiagnosticDetector>(sp => sp.GetRequiredService<ExceptionTracker>());
        }

        if (options.EnableLockContentionAnalysis)
        {
            services.AddSingleton<LockContentionAnalyzer>();
            services.AddSingleton<IDiagnosticDetector>(sp => sp.GetRequiredService<LockContentionAnalyzer>());
        }

        if (options.EnableAsyncDiagnostics)
            services.AddSingleton<IDiagnosticDetector, AsyncDiagnosticAnalyzer>();

        services.AddSingleton<IDiagnosticDetector, ThreadAnalyzer>();

        // Reporters
        if (options.Reporter.EnableConsoleReporter)
            services.AddSingleton<IMetricReporter, ConsoleReporter>();

        if (options.Reporter.EnableJsonReporter)
        {
            if (options.Reporter.JsonOutputPath is not null)
                services.AddSingleton<IMetricReporter>(new JsonReporter(options.Reporter.JsonOutputPath));
            else
                services.AddSingleton<IMetricReporter, JsonReporter>();
        }

        if (options.Reporter.EnableLoggerReporter)
            services.AddSingleton<IMetricReporter, LoggerReporter>();

        // Hosted service
        services.AddHostedService<DotWatchHostedService>();

        return services;
    }
}
