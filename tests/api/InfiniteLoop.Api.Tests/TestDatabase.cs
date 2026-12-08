using Npgsql;

namespace InfiniteLoop.Api.Tests;

/// <summary>
/// A throwaway database on a real PostgreSQL server, created per test factory and dropped afterwards (BE-C11).
/// It uses the server from <c>podman compose up -d db</c> by default; CI points <c>TEST_POSTGRES_ADMIN</c> at its own service.
/// </summary>
public sealed class TestDatabase : IDisposable
{
    private const string DefaultAdminConnection = "Host=127.0.0.1;Port=5432;Username=app;Database=postgres";

    private readonly string adminConnection =
        Environment.GetEnvironmentVariable("TEST_POSTGRES_ADMIN") ?? DefaultAdminConnection;

    public TestDatabase()
    {
        Name = "it_" + Guid.NewGuid().ToString("N");
        Execute($"CREATE DATABASE \"{Name}\"");
        ConnectionString = new NpgsqlConnectionStringBuilder(adminConnection) { Database = Name }.ConnectionString;
    }

    public string Name { get; }

    public string ConnectionString { get; }

    public void Dispose()
    {
        NpgsqlConnection.ClearAllPools();
        Execute($"DROP DATABASE IF EXISTS \"{Name}\" WITH (FORCE)");
    }

    private void Execute(string sql)
    {
        using var connection = new NpgsqlConnection(adminConnection);
        try
        {
            connection.Open();
        }
        catch (NpgsqlException exception)
        {
            throw new InvalidOperationException(
                "PostgreSQL is not reachable for the integration tests. Start it with 'podman compose up -d db', or set TEST_POSTGRES_ADMIN.",
                exception);
        }

        using var command = connection.CreateCommand();
#pragma warning disable CA2100 // The statement only contains a database name this class generated itself.
        command.CommandText = sql;
#pragma warning restore CA2100
        command.ExecuteNonQuery();
    }
}
