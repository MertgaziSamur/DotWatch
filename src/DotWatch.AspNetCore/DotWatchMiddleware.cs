using System.Diagnostics;
using Microsoft.AspNetCore.Http;

namespace DotWatch.AspNetCore;

public sealed class DotWatchMiddleware
{
    private readonly RequestDelegate _next;
    private readonly HttpMetricsCollector _metricsCollector;

    public DotWatchMiddleware(RequestDelegate next, HttpMetricsCollector metricsCollector)
    {
        _next = next;
        _metricsCollector = metricsCollector;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();
            _metricsCollector.Record(
                context.Request.Method,
                context.Request.Path,
                context.Response.StatusCode,
                stopwatch.Elapsed);
        }
    }
}
