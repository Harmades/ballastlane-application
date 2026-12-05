using Npgsql;
using Tasked.Application.Abstractions;
using Tasked.Domain.Tasks;
using Tasked.Domain.Users;

namespace Tasked.Infrastructure.Seeding;

/// <summary>
/// Seeds the demo users and tasks when the database has no users (TR-83, L-02). Dates are relative to today (UTC),
/// and tasks are written with <see cref="TaskItem.Rehydrate"/> so the overdue sample can bypass BR-T-07.
/// </summary>
public sealed class DemoDataSeeder(
    IUserRepository users,
    ITaskRepository tasks,
    IPasswordHasher hasher,
    TimeProvider time,
    NpgsqlDataSource dataSource)
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        await using (var any = dataSource.CreateCommand("SELECT EXISTS (SELECT 1 FROM users)"))
        {
            if ((bool)(await any.ExecuteScalarAsync(cancellationToken))!)
            {
                return;
            }
        }

        var now = time.GetUtcNow();
        var today = DateOnly.FromDateTime(now.UtcDateTime);

        var demo = await AddUserAsync("demo@tasked.local", "Demo User", "Demo1234!", now, cancellationToken);
        var alex = await AddUserAsync("alex@tasked.local", "Alex", "Alex1234!", now, cancellationToken);

        (string Title, string? Description, TaskItemStatus Status, int Days)[] demoTasks =
        [
            ("Send meeting notes to the client", "Include the action items from Thursday.", TaskItemStatus.InProgress, -3),
            ("Renew the office lease", null, TaskItemStatus.Completed, -5),
            ("Review the Q1 budget draft", "Check travel and software lines with finance.", TaskItemStatus.InProgress, 0),
            ("Book flights for the conference", null, TaskItemStatus.NotStarted, 2),
            ("Prepare the sprint demo", "Five-minute walkthrough of the new task filters.", TaskItemStatus.NotStarted, 7),
            ("Plan the team offsite", "Shortlist three venues and send a poll.", TaskItemStatus.NotStarted, 14),
        ];
        (string Title, string? Description, TaskItemStatus Status, int Days)[] alexTasks =
        [
            ("Update the onboarding guide", null, TaskItemStatus.InProgress, 4),
            ("Order new laptops", "Two for the design team.", TaskItemStatus.NotStarted, 10),
        ];

        foreach (var (owner, list) in new[] { (demo, demoTasks), (alex, alexTasks) })
        {
            foreach (var (title, description, status, days) in list)
            {
                var task = TaskItem.Rehydrate(Guid.CreateVersion7(now), owner.Id, title, description, status, today.AddDays(days), now, now, 1);
                await tasks.AddAsync(task, cancellationToken);
            }
        }
    }

    private async Task<User> AddUserAsync(string email, string name, string password, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var registration = UserRegistration.Validate(email, name, password).Value;
        var user = User.Create(Guid.CreateVersion7(now), registration, hasher.Hash(password), now);
        await users.AddAsync(user, cancellationToken);
        return user;
    }
}
