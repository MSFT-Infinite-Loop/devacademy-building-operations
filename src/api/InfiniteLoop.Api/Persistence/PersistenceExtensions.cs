using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace InfiniteLoop.Api.Persistence;

public static class PersistenceExtensions
{
    public const string ConnectionName = "Default";

    public static IServiceCollection AddApiPersistence(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);

        // The connection string is read when the context is first created, so a host that never touches the
        // database (for example the build-time OpenAPI generator) starts without one.
        services.AddDbContext<AppDbContext>((provider, options) =>
        {
            var connectionString = provider.GetRequiredService<IConfiguration>().GetConnectionString(ConnectionName)
                ?? throw new InvalidOperationException($"ConnectionStrings:{ConnectionName} is not configured.");
            options.UseNpgsql(connectionString);
        });

        services.AddDataProtection()
            .SetApplicationName("InfiniteLoop")
            .PersistKeysToDbContext<AppDbContext>();

        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: [Infrastructure.HealthEndpoints.ReadyTag]);

        services.AddOptions<DemoSeedOptions>().BindConfiguration(DemoSeedOptions.SectionName);
        services.AddScoped<DemoSeed>();

        return services;
    }

    /// <summary>
    /// Applies pending migrations, makes sure the shared Data Protection key ring exists and, when asked, runs the idempotent seed.
    /// Used by the one-shot <c>migrate</c> command and by tests, never at normal startup. Creating the first key here means
    /// replicas that start later all read the same key instead of racing to create their own.
    /// </summary>
    public static async Task MigrateDatabaseAsync(this IServiceProvider services, bool seed, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync(cancellationToken);

        var keys = scope.ServiceProvider.GetRequiredService<IKeyManager>();
        if (keys.GetAllKeys().Count == 0)
        {
            var now = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow();
            keys.CreateNewKey(now, now.AddDays(90));
        }

        if (seed)
        {
            await scope.ServiceProvider.GetRequiredService<DemoSeed>().RunAsync(cancellationToken);
        }
    }
}

internal sealed class DatabaseHealthCheck(AppDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            return await db.Database.CanConnectAsync(cancellationToken)
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("The database is not reachable.");
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return HealthCheckResult.Unhealthy("The database is not reachable.", exception);
        }
    }
}
