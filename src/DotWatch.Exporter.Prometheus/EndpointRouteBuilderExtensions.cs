using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Prometheus;

namespace DotWatch.Exporter.Prometheus;

public static class EndpointRouteBuilderExtensions
{
    public static IEndpointRouteBuilder MapDotWatchPrometheus(this IEndpointRouteBuilder endpoints, string path = "/metrics")
    {
        endpoints.MapMetrics(path);
        return endpoints;
    }
}
