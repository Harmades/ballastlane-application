using Microsoft.Extensions.Time.Testing;
using Tasked.Application.Tasks;
using Tasked.Domain.Tasks;
using Tasked.Infrastructure.Persistence;
using Tasked.Infrastructure.Security;
using Tasked.Infrastructure.Seeding;

namespace Tasked.Infrastructure.Tests.Seeding;

[Collection(PostgresCollection.Name)]
public sealed class DemoDataSeederTests(PostgresFixture postgres)
{
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 5, 10, 0, 0, TimeSpan.Zero));

    [Fact]
    public async Task L_02_Seeds_demo_users_and_tasks_relative_to_today_once()
    {
        await using var db = await postgres.CreateDatabaseAsync();
        await new MigrationRunner(db).ApplyAsync(TestContext.Current.CancellationToken);
        var users = new UserRepository(db);
        var tasks = new TaskRepository(db);
        var hasher = new Pbkdf2PasswordHasher();
        var seeder = new DemoDataSeeder(users, tasks, hasher, _time, db);
        var ct = TestContext.Current.CancellationToken;

        await seeder.SeedAsync(ct);
        await seeder.SeedAsync(ct);

        var demo = await users.GetByNormalizedEmailAsync("demo@tasked.local", ct);
        var alex = await users.GetByNormalizedEmailAsync("alex@tasked.local", ct);
        demo.ShouldNotBeNull();
        alex.ShouldNotBeNull();
        hasher.Verify(demo.PasswordHash, "Demo1234!").ShouldNotBe(Application.Abstractions.PasswordVerification.Failed);

        var all = TaskQueryParser.Parse(null, null, 0, 100).Value;
        var demoTasks = await tasks.ListAsync(demo.Id, all, ct);
        demoTasks.Count.ShouldBe(6);
        demoTasks.Select(t => t.Status).Distinct().Count().ShouldBe(3);
        var today = new DateOnly(2026, 12, 5);
        demoTasks.Count(t => t.IsOverdue(today)).ShouldBe(1);
        demoTasks.ShouldContain(t => t.DueDate == today.AddDays(14));
        (await tasks.ListAsync(alex.Id, all, ct)).Count.ShouldBe(2);
    }

    [Fact]
    public async Task Does_nothing_when_users_already_exist()
    {
        await using var db = await postgres.CreateDatabaseAsync();
        await new MigrationRunner(db).ApplyAsync(TestContext.Current.CancellationToken);
        var users = new UserRepository(db);
        await users.AddAsync(Persistence.UserRepositoryTests.NewUser(), TestContext.Current.CancellationToken);

        await new DemoDataSeeder(users, new TaskRepository(db), new Pbkdf2PasswordHasher(), _time, db).SeedAsync(TestContext.Current.CancellationToken);

        (await users.GetByNormalizedEmailAsync("demo@tasked.local", TestContext.Current.CancellationToken)).ShouldBeNull();
    }
}
