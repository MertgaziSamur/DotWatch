namespace DotWatch.Core.Configuration;

public sealed class DatabaseOptions
{
    public TimeSpan SlowQueryThreshold { get; set; } = TimeSpan.FromMilliseconds(500);
    public bool EnableNPlusOneDetection { get; set; } = true;
    public bool TrackQueryParameters { get; set; }
    public int NPlusOneThreshold { get; set; } = 5;
    public TimeSpan NPlusOneWindowDuration { get; set; } = TimeSpan.FromSeconds(2);
}
