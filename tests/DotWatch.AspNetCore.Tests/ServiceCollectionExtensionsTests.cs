using DotWatch.Core.Abstractions;
using DotWatch.Core.Configuration;
using FluentAssertions;
using Xunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DotWatch.AspNetCore.Tests;

public class ServiceCollectionExtensionsTests
{
    [Fact]
    public void AddDotWatch_RegistersAllRequiredServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        services.AddDotWatch(options =>
        {
            options.EnableCpuCollector = true;
            options.EnableMemoryCollector = true;
            options.EnableGcCollector = true;
            options.EnableThreadPoolCollector = true;
            options.EnableDeadlockDetection = true;
            options.EnableContentionMonitoring = true;
            options.Reporter.EnableConsoleReporter = false;
        });

        var provider = services.BuildServiceProvider();

        provider.GetRequiredService<IStorageProvider>().Should().NotBeNull();
        provider.GetServices<IMetricCollector>().Should().NotBeEmpty();
        provider.GetServices<IDiagnosticDetector>().Should().NotBeEmpty();
    }

    [Fact]
    public void AddDotWatch_WithCustomOptions_AppliesConfiguration()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        services.AddDotWatch(options =>
        {
            options.CollectionInterval = TimeSpan.FromSeconds(10);
            options.EnableCpuCollector = false;
            options.Reporter.EnableConsoleReporter = false;
        });

        var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<DotWatchOptions>>();

        options.Value.CollectionInterval.Should().Be(TimeSpan.FromSeconds(10));
        options.Value.EnableCpuCollector.Should().BeFalse();
    }

    [Fact]
    public void AddDotWatch_WithThresholds_RegistersThresholds()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        services.AddDotWatch(options =>
        {
            options.CpuThreshold = new CpuAlertThreshold { WarningPercent = 60, CriticalPercent = 85 };
            options.MemoryThreshold = new MemoryAlertThreshold { WarningMegabytes = 256, CriticalMegabytes = 512 };
            options.Reporter.EnableConsoleReporter = false;
        });

        var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<DotWatchOptions>>();

        options.Value.CpuThreshold.Should().NotBeNull();
        options.Value.CpuThreshold!.WarningPercent.Should().Be(60);
        options.Value.MemoryThreshold.Should().NotBeNull();
        options.Value.MemoryThreshold!.CriticalMegabytes.Should().Be(512);
    }
}
