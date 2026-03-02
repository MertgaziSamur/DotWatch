using System.Net;
using System.Net.Http.Json;
using DotWatch.AspNetCore;
using DotWatch.Core.Configuration;
using FluentAssertions;
using Xunit;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace DotWatch.AspNetCore.Tests;

public class DotWatchIntegrationTests : IAsyncDisposable
{
    private readonly IHost _host;
    private readonly HttpClient _client;

    public DotWatchIntegrationTests()
    {
        _host = new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                webBuilder.UseTestServer();
                webBuilder.ConfigureServices(services =>
                {
                    services.AddDotWatch(options =>
                    {
                        options.CollectionInterval = TimeSpan.FromSeconds(60);
                        options.Reporter.EnableConsoleReporter = false;
                    });
                    services.AddRouting();
                });
                webBuilder.Configure(app =>
                {
                    app.UseDotWatch();
                    app.UseRouting();
                    app.UseEndpoints(endpoints =>
                    {
                        endpoints.MapGet("/test", () => "Hello DotWatch");
                        endpoints.MapDotWatch();
                    });
                });
            })
            .Build();

        _host.Start();
        _client = _host.GetTestClient();
    }

    [Fact]
    public async Task Middleware_TracksHttpRequests()
    {
        var response = await _client.GetAsync("/test");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Be("Hello DotWatch");
    }

    [Fact]
    public async Task MetricsEndpoint_ReturnsJson()
    {
        // Make a request to generate HTTP metrics
        await _client.GetAsync("/test");

        var response = await _client.GetAsync("/dotwatch/metrics");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/json");
    }

    [Fact]
    public async Task EventsEndpoint_ReturnsJson()
    {
        var response = await _client.GetAsync("/dotwatch/events");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/json");
    }

    [Fact]
    public async Task LiveEndpoint_ReturnsCurrentMetrics()
    {
        var response = await _client.GetAsync("/dotwatch/live");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await response.Content.ReadFromJsonAsync<LiveResponse>();
        json.Should().NotBeNull();
        json!.Metrics.Should().NotBeEmpty();
    }

    public async ValueTask DisposeAsync()
    {
        _client.Dispose();
        await _host.StopAsync();
        _host.Dispose();
    }

    private sealed class LiveResponse
    {
        public DateTimeOffset Timestamp { get; set; }
        public List<MetricItem> Metrics { get; set; } = [];
        public List<object> Events { get; set; } = [];
    }

    private sealed class MetricItem
    {
        public string Name { get; set; } = "";
        public double Value { get; set; }
        public string Unit { get; set; } = "";
    }
}
