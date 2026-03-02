using System.Diagnostics.Tracing;

namespace DotWatch.EntityFrameworkCore.Internal;

internal sealed class ConnectionPoolEventListener : EventListener
{
    private long _opened;
    private long _closed;
    private long _active;
    private long _idle;

    protected override void OnEventSourceCreated(EventSource eventSource)
    {
        if (eventSource.Name is "Microsoft.Data.SqlClient.EventSource"
            or "Npgsql"
            or "Microsoft-AdoNet-SystemData")
        {
            EnableEvents(eventSource, EventLevel.Informational, EventKeywords.All);
        }
    }

    protected override void OnEventWritten(EventWrittenEventArgs eventData)
    {
        if (eventData.Payload is null) return;

        switch (eventData.EventName)
        {
            case "OpenConnectionOpened":
            case "ConnectionOpened":
                Interlocked.Increment(ref _opened);
                Interlocked.Increment(ref _active);
                break;

            case "CloseConnectionClosed":
            case "ConnectionClosed":
                Interlocked.Increment(ref _closed);
                Interlocked.Decrement(ref _active);
                break;

            case "ConnectionReturned":
                Interlocked.Decrement(ref _active);
                Interlocked.Increment(ref _idle);
                break;

            case "ConnectionBorrowed":
                Interlocked.Increment(ref _active);
                Interlocked.Decrement(ref _idle);
                break;
        }
    }

    public ConnectionPoolStats GetStats() => new()
    {
        ActiveConnections = Interlocked.Read(ref _active),
        IdleConnections = Interlocked.Read(ref _idle),
        TotalOpened = Interlocked.Read(ref _opened),
        TotalClosed = Interlocked.Read(ref _closed)
    };
}
