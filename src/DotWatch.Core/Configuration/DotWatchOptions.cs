namespace DotWatch.Core.Configuration;

public sealed class DotWatchOptions
{
    public TimeSpan CollectionInterval { get; set; } = TimeSpan.FromSeconds(5);
    public bool EnableCpuCollector { get; set; } = true;
    public bool EnableMemoryCollector { get; set; } = true;
    public bool EnableGcCollector { get; set; } = true;
    public bool EnableThreadPoolCollector { get; set; } = true;
    public bool EnableProcessRuntimeCollector { get; set; } = true;
    public bool EnableNetworkIOCollector { get; set; } = true;
    public bool EnableDeadlockDetection { get; set; } = true;
    public bool EnableContentionMonitoring { get; set; } = true;
    public bool EnableExceptionTracking { get; set; } = true;
    public bool EnableLockContentionAnalysis { get; set; } = true;
    public bool EnableAsyncDiagnostics { get; set; } = true;
    public CpuAlertThreshold? CpuThreshold { get; set; }
    public MemoryAlertThreshold? MemoryThreshold { get; set; }
    public StorageOptions Storage { get; set; } = new();
    public ReporterOptions Reporter { get; set; } = new();
}
