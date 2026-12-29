using Npgsql;
using Testcontainers.PostgreSql;

namespace AssetFlow.Api.Tests.Support;

/// <summary>
/// Un serveur PostgreSQL réel pour toute la collection de tests. Chaque classe de test obtient sa propre base.
/// Sans Docker, définir <c>ASSETFLOW_TEST_CONNECTION_STRING</c> vers un serveur autorisant <c>CREATE DATABASE</c>.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    public const string ConnectionStringVariable = "ASSETFLOW_TEST_CONNECTION_STRING";

    private PostgreSqlContainer? _container;
    private string _serverConnectionString = string.Empty;

    public async Task InitializeAsync()
    {
        var external = Environment.GetEnvironmentVariable(ConnectionStringVariable);
        if (!string.IsNullOrWhiteSpace(external))
        {
            _serverConnectionString = external;
            return;
        }

        _container = new PostgreSqlBuilder("postgres:17-alpine")
            .WithUsername("app")
            .WithPassword("test-only-password")
            .WithDatabase("assetflow_fixture")
            .Build();

        await _container.StartAsync();
        _serverConnectionString = _container.GetConnectionString();
    }

    /// <summary>Crée une base vide dédiée à un test et renvoie sa chaîne de connexion et son nom.</summary>
    public async Task<(string ConnectionString, string DatabaseName)> CreateDatabaseAsync()
    {
        var databaseName = $"assetflow_test_{Guid.NewGuid():N}";

        await using var connection = new NpgsqlConnection(_serverConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"CREATE DATABASE \"{databaseName}\"", connection);
        await command.ExecuteNonQueryAsync();

        var builder = new NpgsqlConnectionStringBuilder(_serverConnectionString) { Database = databaseName };
        return (builder.ConnectionString, databaseName);
    }

    public async Task DropDatabaseAsync(string databaseName)
    {
        await using var connection = new NpgsqlConnection(_serverConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{databaseName}\" WITH (FORCE)", connection);
        await command.ExecuteNonQueryAsync();
    }

    public async Task DisposeAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }
}

[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "PostgreSQL";
}
