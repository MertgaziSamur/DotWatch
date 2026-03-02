using System.Diagnostics.Tracing;
using DotWatch.Core.Abstractions;
using DotWatch.Core.Models;

namespace DotWatch.Core.Collectors;

public sealed class NetworkIOCollector : IMetricCollector, IDisposable
{
    public string Name => "NetworkIO";

    private readonly NetworkEventListener _listener;

    public NetworkIOCollector()
    {
        _listener = new NetworkEventListener();
    }

    public Task<IReadOnlyList<MetricSnapshot>> CollectAsync(CancellationToken cancellationToken = default)
    {
        var stats = _listener.TakeSnapshot();

        var snapshots = new List<MetricSnapshot>
        {
            new()
            {
                Name = "net.bytes_sent",
                Value = stats.BytesSent,
                Unit = "bytes",
                Type = MetricType.Counter
            },
            new()
            {
                Name = "net.bytes_received",
                Value = stats.BytesReceived,
                Unit = "bytes",
                Type = MetricType.Counter
            },
            new()
            {
                Name = "net.active_connections",
                Value = stats.ActiveConnections,
                Unit = "connections",
                Type = MetricType.Gauge
            },
            new()
            {
                Name = "net.dns_lookups_total",
                Value = stats.DnsLookupsTotal,
                Unit = "count",
                Type = MetricType.Counter
            },
            new()
            {
                Name = "net.dns_avg_duration_ms",
                Value = stats.DnsLookupsTotal > 0
                    ? Math.Round(stats.DnsTotalDurationMs / stats.DnsLookupsTotal, 2)
                    : 0,
                Unit = "ms",
                Type = MetricType.Gauge
            },
            new()
            {
                Name = "net.http_requests_started",
                Value = stats.HttpRequestsStarted,
                Unit = "count",
                Type = MetricType.Counter
            },
            new()
            {
                Name = "net.http_requests_failed",
                Value = stats.HttpRequestsFailed,
                Unit = "count",
                Type = MetricType.Counter
            }
        };

        return Task.FromResult<IReadOnlyList<MetricSnapshot>>(snapshots);
    }

    public void Dispose() => _listener.Dispose();
}

internal sealed class NetworkEventListener : EventListener
{
    private long _bytesSent;
    private long _bytesReceived;
    private long _activeConnections;
    private long _dnsLookupsTotal;
    private double _dnsTotalDurationMs;
    private long _httpRequestsStarted;
    private long _httpRequestsFailed;
    private readonly object _lock = new();

    protected override void OnEventSourceCreated(EventSource eventSource)
    {
        switch (eventSource.Name)
        {
            case "System.Net.Sockets":
            case "System.Net.NameResolution":
            case "System.Net.Http":
                EnableEvents(eventSource, EventLevel.LogAlways, EventKeywords.All,
                    new Dictionary<string, string?> { ["EventCounterIntervalSec"] = "1" });
                break;
        }
    }

    protected override void OnEventWritten(EventWrittenEventArgs eventData)
    {
        if (eventData.EventName == "EventCounters" && eventData.Payload?.Count > 0)
        {
            HandleEventCounter(eventData);
            return;
        }

        switch (eventData.EventSource.Name)
        {
            case "System.Net.Sockets":
                HandleSocketEvent(eventData);
                break;
            case "System.Net.NameResolution":
                HandleDnsEvent(eventData);
                break;
            case "System.Net.Http":
                HandleHttpEvent(eventData);
                break;
        }
    }

    private void HandleEventCounter(EventWrittenEventArgs eventData)
    {
        if (eventData.Payload?[0] is not IDictionary<string, object> payload)
            return;

        if (!payload.TryGetValue("Name", out var nameObj))
            return;

        var name = nameObj?.ToString();
        var value = payload.TryGetValue("Mean", out var meanObj) ? Convert.ToDouble(meanObj)
            : payload.TryGetValue("Increment", out var incObj) ? Convert.ToDouble(incObj)
            : 0;

        lock (_lock)
        {
            switch (name)
            {
                case "bytes-sent":
                    _bytesSent += (long)value;
                    break;
                case "bytes-received":
                    _bytesReceived += (long)value;
                    break;
                case "current-outgoing-connect-attempts":
                    _activeConnections = (long)value;
                    break;
                case "dns-lookups-requested":
                    _dnsLookupsTotal += (long)value;
                    break;
                case "dns-lookups-duration":
                    _dnsTotalDurationMs += value;
                    break;
                case "requests-started":
                    _httpRequestsStarted += (long)value;
                    break;
                case "requests-failed":
                    _httpRequestsFailed += (long)value;
                    break;
            }
        }
    }

    private void HandleSocketEvent(EventWrittenEventArgs eventData)
    {
        switch (eventData.EventName)
        {
            case "ConnectStart":
                Interlocked.Increment(ref _activeConnections);
                break;
            case "ConnectStop":
                break;
            case "ConnectFailed":
                Interlocked.Decrement(ref _activeConnections);
                break;
        }
    }

    private void HandleDnsEvent(EventWrittenEventArgs eventData)
    {
        if (eventData.EventName == "ResolutionStart")
            Interlocked.Increment(ref _dnsLookupsTotal);
    }

    private void HandleHttpEvent(EventWrittenEventArgs eventData)
    {
        switch (eventData.EventName)
        {
            case "RequestStart":
                Interlocked.Increment(ref _httpRequestsStarted);
                break;
            case "RequestFailed":
                Interlocked.Increment(ref _httpRequestsFailed);
                break;
        }
    }

    public NetworkStats TakeSnapshot()
    {
        lock (_lock)
        {
            return new NetworkStats
            {
                BytesSent = Interlocked.Read(ref _bytesSent),
                BytesReceived = Interlocked.Read(ref _bytesReceived),
                ActiveConnections = Interlocked.Read(ref _activeConnections),
                DnsLookupsTotal = Interlocked.Read(ref _dnsLookupsTotal),
                DnsTotalDurationMs = _dnsTotalDurationMs,
                HttpRequestsStarted = Interlocked.Read(ref _httpRequestsStarted),
                HttpRequestsFailed = Interlocked.Read(ref _httpRequestsFailed)
            };
        }
    }
}

internal sealed class NetworkStats
{
    public long BytesSent { get; init; }
    public long BytesReceived { get; init; }
    public long ActiveConnections { get; init; }
    public long DnsLookupsTotal { get; init; }
    public double DnsTotalDurationMs { get; init; }
    public long HttpRequestsStarted { get; init; }
    public long HttpRequestsFailed { get; init; }
}
