using System.Data.Common;

using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Hosting;

using Orca.Store.EntityFrameworkCore;

using Respawn;

using Testcontainers.MsSql;

namespace FunctionalTests.Seedwork;

public class EntityFrameworkTestServerLifetime : IAsyncTestServerLifetime
{
    private readonly MsSqlContainer _container;

    private readonly DbProviderFactory _providerFactory = SqlClientFactory.Instance;

    private DbConnection _connection;

    private Respawner _respawner;

    public EntityFrameworkTestServerLifetime(MsSqlContainer container)
    {
        _container = container;
    }

    public async Task SetUpAsync(TestServer server)
    {
        await _container.StartAsync();

        var connectionString = _container.GetConnectionString();
        _connection = _providerFactory.CreateConnection(connectionString);

        await _connection.OpenAsync();

        await server.Services.MigrateDbContextAsync<OrcaDbContext>();

        _respawner = await CreateCheckpointAsync();
    }

    public async Task CleanUpAsync(TestServer server)
    {
        await _respawner.ResetAsync(_connection);
    }

    public async Task TearDownAsync(TestServer server)
    {
        await _connection.CloseAsync();

        await _container.StopAsync();
    }

    private async Task<Respawner> CreateCheckpointAsync()
    {
        var respawner = await Respawner.CreateAsync(_connection, new RespawnerOptions
        {
            TablesToIgnore = ["__EFMigrationsHistory"],
            WithReseed = true
        });

        return respawner;
    }
}
