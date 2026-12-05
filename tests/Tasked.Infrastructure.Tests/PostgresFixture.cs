using Npgsql;
using Tasked.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace Tasked.Infrastructure.Tests;

/// <summary>One PostgreSQL container per test run (TR-73). Tests isolate data by using fresh owners or fresh databases.</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public NpgsqlDataSource DataSource { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        DataSource = NpgsqlDataSource.Create(_container.GetConnectionString());
        await new MigrationRunner(DataSource).ApplyAsync(CancellationToken.None);
    }

    /// <summary>Creates an empty, unmigrated database for tests that need a clean slate.</summary>
    public async Task<NpgsqlDataSource> CreateDatabaseAsync()
    {
        var name = "db_" + Guid.NewGuid().ToString("N");
        await using (var command = DataSource.CreateCommand($"CREATE DATABASE {name}"))
        {
            await command.ExecuteNonQueryAsync();
        }

        var builder = new NpgsqlConnectionStringBuilder(_container.GetConnectionString()) { Database = name };
        return NpgsqlDataSource.Create(builder.ConnectionString);
    }

    public async ValueTask DisposeAsync()
    {
        await DataSource.DisposeAsync();
        await _container.DisposeAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "Postgres";
}
