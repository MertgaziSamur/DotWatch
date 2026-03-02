namespace DotWatch.Core.Configuration;

public sealed class MemoryAlertThreshold
{
    public long WarningMegabytes { get; set; } = 512;
    public long CriticalMegabytes { get; set; } = 1024;
}
