namespace DotWatch.Core.Configuration;

public sealed class CpuAlertThreshold
{
    public double WarningPercent { get; set; } = 70;
    public double CriticalPercent { get; set; } = 90;
}
