using DotWatch.Core.Abstractions;
using DotWatch.Storage.Relational.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DotWatch.Storage.Relational;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDotWatchRelationalStorage(
        this IServiceCollection services,
        Action<RelationalStorageOptions> configure)
    {
        var options = new RelationalStorageOptions { ConnectionString = "" };
        configure(options);

        if (string.IsNullOrWhiteSpace(options.ConnectionString))
            throw new ArgumentException("ConnectionString is required for relational storage.");

        services.AddSingleton(options);

        services.AddDbContext<DotWatchDbContext>((sp, dbOptions) =>
        {
            switch (options.DatabaseType)
            {
                case DatabaseType.PostgreSql:
                    dbOptions.UseNpgsql(options.ConnectionString);
                    break;
                case DatabaseType.SqlServer:
                    dbOptions.UseSqlServer(options.ConnectionString);
                    break;
                case DatabaseType.Sqlite:
                default:
                    dbOptions.UseSqlite(options.ConnectionString);
                    break;
            }
        });

        services.AddSingleton<RelationalStorageProvider>();
        services.RemoveAll<IStorageProvider>();
        services.AddSingleton<IStorageProvider>(sp => sp.GetRequiredService<RelationalStorageProvider>());

        services.AddHostedService<RetentionCleanupService>();

        return services;
    }

    /// <summary>
    /// Ensures the DotWatch database schema is created. Call during application startup.
    /// </summary>
    public static async Task EnsureDotWatchDatabaseAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DotWatchDbContext>();
        await db.Database.EnsureCreatedAsync();
    }
}
