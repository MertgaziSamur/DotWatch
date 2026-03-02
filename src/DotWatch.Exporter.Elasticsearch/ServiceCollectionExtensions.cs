using DotWatch.Core.Abstractions;
using Elastic.Clients.Elasticsearch;
using Elastic.Transport;
using Microsoft.Extensions.DependencyInjection;

namespace DotWatch.Exporter.Elasticsearch;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDotWatchElasticsearch(
        this IServiceCollection services,
        Action<ElasticsearchExporterOptions> configure)
    {
        var options = new ElasticsearchExporterOptions();
        configure(options);

        services.AddSingleton(options);

        services.AddSingleton<ElasticsearchClient>(sp =>
        {
            var settings = new ElasticsearchClientSettings(
                new StaticNodePool(options.NodeUrls.Select(u => new Uri(u))));

            if (!string.IsNullOrWhiteSpace(options.ApiKey))
                settings = settings.Authentication(new ApiKey(options.ApiKey));
            else if (!string.IsNullOrWhiteSpace(options.Username) && !string.IsNullOrWhiteSpace(options.Password))
                settings = settings.Authentication(new BasicAuthentication(options.Username, options.Password));

            return new ElasticsearchClient(settings);
        });

        services.AddSingleton<ElasticsearchEventSink>();
        services.AddSingleton<ElasticsearchMetricSink>();
        services.AddSingleton<ElasticsearchReporter>();
        services.AddSingleton<IMetricReporter>(sp => sp.GetRequiredService<ElasticsearchReporter>());

        return services;
    }
}
