using System.Text.Json;
using System.Text.Json.Serialization;
using DotWatch.Core.Abstractions;
using DotWatch.Core.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace DotWatch.AspNetCore;

public static class EndpointRouteBuilderExtensions
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    public static IEndpointRouteBuilder MapDotWatch(this IEndpointRouteBuilder endpoints, string prefix = "/dotwatch")
    {
        var group = endpoints.MapGroup(prefix);

        group.MapGet("/metrics", async (HttpContext context) =>
        {
            var storage = context.RequestServices.GetRequiredService<IStorageProvider>();
            var metrics = await storage.QueryAsync(new MetricQuery { Limit = 100 });
            return Results.Json(new { Timestamp = DateTimeOffset.UtcNow, Metrics = metrics }, JsonOptions);
        });

        group.MapGet("/metrics/{name}", async (string name, HttpContext context) =>
        {
            var storage = context.RequestServices.GetRequiredService<IStorageProvider>();
            var metrics = await storage.QueryAsync(new MetricQuery { MetricName = name, Limit = 50 });
            return Results.Json(new { Timestamp = DateTimeOffset.UtcNow, MetricName = name, Metrics = metrics }, JsonOptions);
        });

        group.MapGet("/events", async (HttpContext context) =>
        {
            var storage = context.RequestServices.GetRequiredService<IStorageProvider>();
            var events = await storage.GetEventsAsync(50);
            return Results.Json(new { Timestamp = DateTimeOffset.UtcNow, Events = events }, JsonOptions);
        });

        group.MapGet("/live", async (HttpContext context) =>
        {
            var collectors = context.RequestServices.GetServices<IMetricCollector>();
            var detectors = context.RequestServices.GetServices<IDiagnosticDetector>();

            var metrics = new List<MetricSnapshot>();
            var events = new List<DiagnosticEvent>();

            foreach (var collector in collectors)
            {
                var result = await collector.CollectAsync(context.RequestAborted);
                metrics.AddRange(result);
            }

            foreach (var detector in detectors)
            {
                var result = await detector.AnalyzeAsync(context.RequestAborted);
                events.AddRange(result);
            }

            return Results.Json(new
            {
                Timestamp = DateTimeOffset.UtcNow,
                Metrics = metrics,
                Events = events
            }, JsonOptions);
        });

        return endpoints;
    }
}
