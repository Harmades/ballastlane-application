using Tasked.Infrastructure.Persistence;

namespace Tasked.Infrastructure.Tests.Persistence;

[Collection(PostgresCollection.Name)]
public sealed class MigrationRunnerTests(PostgresFixture postgres)
{
    [Fact]
    public async Task TR_13_Migrations_create_the_schema_and_record_themselves()
    {
        await using var db = await postgres.CreateDatabaseAsync();

        await new MigrationRunner(db).ApplyAsync(TestContext.Current.CancellationToken);

        (await Scalar(db, "SELECT count(*) FROM information_schema.tables WHERE table_name IN ('users','tasks','schema_migrations')")).ShouldBe(3L);
        (await Scalar(db, "SELECT count(*) FROM schema_migrations WHERE id = '0001_initial'")).ShouldBe(1L);
    }

    [Fact]
    public async Task TR_13_Applying_twice_is_a_no_op()
    {
        await using var db = await postgres.CreateDatabaseAsync();
        var runner = new MigrationRunner(db);

        await runner.ApplyAsync(TestContext.Current.CancellationToken);
        await runner.ApplyAsync(TestContext.Current.CancellationToken);

        (await Scalar(db, "SELECT count(*) FROM schema_migrations")).ShouldBe((long)MigrationRunner.Discover().Count);
    }

    private static async Task<object?> Scalar(Npgsql.NpgsqlDataSource db, string sql)
    {
        await using var command = db.CreateCommand(sql);
        return await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);
    }
}
