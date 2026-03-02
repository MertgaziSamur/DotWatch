namespace DotWatch.Core.Configuration;

public sealed class ReporterOptions
{
    public bool EnableConsoleReporter { get; set; } = true;
    public bool EnableJsonReporter { get; set; }
    public bool EnableLoggerReporter { get; set; }
    public string? JsonOutputPath { get; set; }
}
