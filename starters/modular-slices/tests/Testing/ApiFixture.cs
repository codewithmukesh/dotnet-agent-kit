using Microsoft.Data.SqlClient;
using Respawn;
using Respawn.Graph;
using Testcontainers.MsSql;
using Xunit;

namespace ModularSlices.Testing;

/// <summary>
/// One SQL Server container and one API per test assembly (registered with [assembly: AssemblyFixture]).
/// Tests reset the data, never the container.
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    private readonly MsSqlContainer sqlServer = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();
    private Respawner? respawner;

    public ApiFactory Factory { get; private set; } = null!;

    /// <summary>The "app" database, not master: migrations create it, as they do in production.</summary>
    public string ConnectionString { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        await sqlServer.StartAsync();
        ConnectionString = new SqlConnectionStringBuilder(sqlServer.GetConnectionString()) { InitialCatalog = "app" }.ConnectionString;
        Factory = new ApiFactory(ConnectionString);
        await Factory.MigrateAsync();   // same code path as the Migrator host

        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        var schemas = Factory.ModuleSchemas;
        respawner = await Respawner.CreateAsync(connection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.SqlServer,
            SchemasToInclude = schemas,
            TablesToIgnore = [.. schemas.Select(schema => new Table(schema, "__EFMigrationsHistory"))],
        });
    }

    /// <summary>Empties every module table. Call at the start of each test.</summary>
    public async Task ResetAsync()
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await respawner!.ResetAsync(connection);
    }

    public async ValueTask DisposeAsync()
    {
        await Factory.DisposeAsync();
        await sqlServer.DisposeAsync();
    }
}
