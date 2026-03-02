namespace DotWatch.EntityFrameworkCore.Internal;

internal sealed class ConnectionPoolStats
{
    public long ActiveConnections { get; init; }
    public long IdleConnections { get; init; }
    public long TotalOpened { get; init; }
    public long TotalClosed { get; init; }
}
