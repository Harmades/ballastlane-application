using System.Globalization;
using Tasked.Application.Tasks;
using Tasked.Domain.Tasks;
using Tasked.Infrastructure.Persistence;

namespace Tasked.Infrastructure.Tests.Persistence;

[Collection(PostgresCollection.Name)]
public sealed class TaskRepositoryTests(PostgresFixture postgres) : IAsyncLifetime
{
    private static readonly DateTimeOffset Created = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
    private readonly TaskRepository _repository = new(postgres.DataSource);
    private readonly UserRepository _users = new(postgres.DataSource);
    private Guid _owner;
    private Guid _otherOwner;

    public async ValueTask InitializeAsync()
    {
        var owner = UserRepositoryTests.NewUser();
        var other = UserRepositoryTests.NewUser();
        await _users.AddAsync(owner, CancellationToken.None);
        await _users.AddAsync(other, CancellationToken.None);
        _owner = owner.Id;
        _otherOwner = other.Id;
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private TaskItem NewTask(string title = "Task", TaskItemStatus status = TaskItemStatus.NotStarted, string dueDate = "2026-12-20", Guid? owner = null, DateTimeOffset? createdAt = null) =>
        TaskItem.Rehydrate(Guid.CreateVersion7(), owner ?? _owner, title, "desc", status,
            DateOnly.Parse(dueDate, CultureInfo.InvariantCulture), createdAt ?? Created, createdAt ?? Created, 1);

    private async Task<TaskItem> Add(TaskItem task)
    {
        await _repository.AddAsync(task, TestContext.Current.CancellationToken);
        return task;
    }

    private async Task<IReadOnlyList<TaskItem>> List(string? filter = null, string? orderby = null, int skip = 0, int size = 20) =>
        await _repository.ListAsync(_owner, TaskQueryParser.Parse(filter, orderby, skip, size).Value, TestContext.Current.CancellationToken);

    [Fact]
    public async Task Added_task_round_trips()
    {
        var task = await Add(NewTask("Round trip", TaskItemStatus.InProgress, "2026-12-24"));

        var stored = await _repository.GetAsync(_owner, task.Id, TestContext.Current.CancellationToken);

        stored.ShouldNotBeNull();
        stored.ShouldSatisfyAllConditions(
            s => s.Title.ShouldBe("Round trip"),
            s => s.Description.ShouldBe("desc"),
            s => s.Status.ShouldBe(TaskItemStatus.InProgress),
            s => s.DueDate.ShouldBe(new DateOnly(2026, 12, 24)),
            s => s.CreatedAt.ShouldBe(Created),
            s => s.OwnerId.ShouldBe(_owner),
            s => s.Version.ShouldBe(1));
    }

    [Fact]
    public async Task TR_33_Another_users_task_is_invisible()
    {
        var foreign = await Add(NewTask(owner: _otherOwner));

        (await _repository.GetAsync(_owner, foreign.Id, TestContext.Current.CancellationToken)).ShouldBeNull();
        (await List()).ShouldNotContain(t => t.Id == foreign.Id);
    }

    [Fact]
    public async Task List_sorts_by_due_date_ascending_by_default()
    {
        await Add(NewTask("late", dueDate: "2026-12-30"));
        await Add(NewTask("early", dueDate: "2026-12-10"));

        (await List()).Select(t => t.Title).ShouldBe(["early", "late"]);
    }

    [Theory]
    [InlineData("title asc", new[] { "a", "b", "c" })]
    [InlineData("title desc", new[] { "c", "b", "a" })]
    [InlineData("dueDate desc", new[] { "c", "a", "b" })]
    public async Task List_honours_orderby(string orderby, string[] expected)
    {
        await Add(NewTask("b", dueDate: "2026-12-10"));
        await Add(NewTask("c", dueDate: "2026-12-30"));
        await Add(NewTask("a", dueDate: "2026-12-20"));

        (await List(orderby: orderby)).Select(t => t.Title).ShouldBe(expected);
    }

    [Fact]
    public async Task Equal_sort_keys_are_ordered_by_id_for_stable_paging()
    {
        var first = await Add(NewTask("same", dueDate: "2026-12-10"));
        var second = await Add(NewTask("same", dueDate: "2026-12-10"));

        (await List()).Select(t => t.Id).ShouldBe([first.Id, second.Id]);
    }

    [Fact]
    public async Task List_pages_with_skip_and_returns_one_extra_item()
    {
        for (var day = 10; day < 15; day++)
        {
            await Add(NewTask($"t{day}", dueDate: $"2026-12-{day}"));
        }

        (await List(size: 2)).Select(t => t.Title).ShouldBe(["t10", "t11", "t12"]);
        (await List(skip: 4, size: 2)).Select(t => t.Title).ShouldBe(["t14"]);
    }

    [Theory]
    [InlineData("status eq 'completed'", new[] { "done" })]
    [InlineData("status ne 'completed'", new[] { "open", "late" })]
    [InlineData("status ne 'completed' and dueDate lt 2026-12-05", new[] { "late" })]
    [InlineData("dueDate ge 2026-12-15", new[] { "open" })]
    [InlineData("not status eq 'notStarted'", new[] { "done" })]
    [InlineData("(status eq 'completed' or dueDate le 2026-12-01) and dueDate ge 2026-11-01", new[] { "late", "done" })]
    [InlineData("createdAt gt 2026-12-01T09:00:00Z", new[] { "done" })]
    public async Task TR_58_Filter_is_translated_to_SQL(string filter, string[] expected)
    {
        await Add(NewTask("open", TaskItemStatus.NotStarted, "2026-12-20"));
        await Add(NewTask("late", TaskItemStatus.NotStarted, "2026-12-01"));
        await Add(NewTask("done", TaskItemStatus.Completed, "2026-12-03", createdAt: Created.AddHours(1)));

        (await List(filter)).Select(t => t.Title).ShouldBe(expected, ignoreOrder: true);
    }

    [Fact]
    public async Task Filter_literals_are_parameters_not_sql()
    {
        await Add(NewTask("open"));

        // A quote-escaped literal is data: it fails status validation instead of reaching SQL.
        TaskQueryParser.Parse("status eq 'x'' OR 1=1 --'", null, null, null).IsSuccess.ShouldBeFalse();
        (await List("dueDate ge 2000-01-01")).Count.ShouldBe(1);
    }

    [Fact]
    public async Task TR_32_Update_with_the_expected_version_saves_and_bumps_the_version()
    {
        var task = await Add(NewTask("before"));
        task.Apply(new TaskPatch { Title = Domain.Common.Optional.Of<string?>("after") }, new DateOnly(2026, 12, 5), Created.AddDays(1)).IsSuccess.ShouldBeTrue();

        (await _repository.UpdateAsync(task, 1, TestContext.Current.CancellationToken)).ShouldBeTrue();

        var stored = await _repository.GetAsync(_owner, task.Id, TestContext.Current.CancellationToken);
        stored!.Title.ShouldBe("after");
        stored.Version.ShouldBe(2);
        stored.UpdatedAt.ShouldBe(Created.AddDays(1));
    }

    [Fact]
    public async Task TR_32_Update_with_a_stale_version_is_refused()
    {
        var task = await Add(NewTask("before"));
        task.Apply(new TaskPatch { Title = Domain.Common.Optional.Of<string?>("after") }, new DateOnly(2026, 12, 5), Created).IsSuccess.ShouldBeTrue();

        (await _repository.UpdateAsync(task, 7, TestContext.Current.CancellationToken)).ShouldBeFalse();
        (await _repository.GetAsync(_owner, task.Id, TestContext.Current.CancellationToken))!.Title.ShouldBe("before");
    }

    [Fact]
    public async Task Delete_removes_only_the_owners_task()
    {
        var mine = await Add(NewTask());
        var theirs = await Add(NewTask(owner: _otherOwner));
        var ct = TestContext.Current.CancellationToken;

        await _repository.DeleteAsync(_owner, mine.Id, ct);
        await _repository.DeleteAsync(_owner, theirs.Id, ct);
        await _repository.DeleteAsync(_owner, Guid.CreateVersion7(), ct);

        (await _repository.GetAsync(_owner, mine.Id, ct)).ShouldBeNull();
        (await _repository.GetAsync(_otherOwner, theirs.Id, ct)).ShouldNotBeNull();
    }
}
