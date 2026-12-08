using InfiniteLoop.Api.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace InfiniteLoop.Api.Tests;

/// <summary>Hosts the API against its own migrated and seeded PostgreSQL database, with the demo accounts enabled.</summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly TestDatabase database;
    private readonly bool ownsDatabase;

    public ApiFactory()
    {
        database = new TestDatabase();
        ownsDatabase = true;
    }

    /// <summary>Another API instance on the same database, standing in for a second replica.</summary>
    protected ApiFactory(TestDatabase shared)
    {
        database = shared;
        ownsDatabase = false;
    }

    protected virtual string EnvironmentName => "Production";

    public ReplicaFactory CreateReplica() => new(database);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.UseEnvironment(EnvironmentName);
        builder.UseSetting("ConnectionStrings:Default", database.ConnectionString);
        builder.UseSetting("Seed:DemoAccounts:Enabled", "true");
        builder.UseSetting("Seed:DemoAccounts:Password", TestAccounts.Password);
        // Generous by default, so the many sign-ins in other tests are not limited; the 429 tests use RateLimitedApiFactory.
        builder.UseSetting("Auth:RateLimit:SignIn:PairPermitLimit", "10000");
        builder.UseSetting("Auth:RateLimit:SignIn:AddressPermitLimit", "10000");
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        host.Services.MigrateDatabaseAsync(seed: true).GetAwaiter().GetResult();
        return host;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && ownsDatabase)
        {
            database.Dispose();
        }
    }
}

public sealed class DevelopmentApiFactory : ApiFactory
{
    protected override string EnvironmentName => "Development";
}

/// <summary>A second API instance sharing the first one's database. Disposing it leaves the database to its owner.</summary>
public sealed class ReplicaFactory : ApiFactory
{
    internal ReplicaFactory(TestDatabase shared)
        : base(shared)
    {
    }
}

/// <summary>Strict sign-in limits (3 per account and 8 per address per minute), one fresh instance per test because the counters live in the process.</summary>
public sealed class RateLimitedApiFactory : ApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("Auth:RateLimit:SignIn:PairPermitLimit", "3");
        builder.UseSetting("Auth:RateLimit:SignIn:AddressPermitLimit", "8");
    }
}