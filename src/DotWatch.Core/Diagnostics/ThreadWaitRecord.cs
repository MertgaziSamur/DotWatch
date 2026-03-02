namespace DotWatch.Core.Diagnostics;

internal sealed class ThreadWaitRecord
{
    public int ThreadId { get; init; }
    public DateTimeOffset FirstSeen { get; init; }
}
