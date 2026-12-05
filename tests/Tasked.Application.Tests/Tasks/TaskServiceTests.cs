using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Tasked.Application.Abstractions;
using Tasked.Application.Tasks;
using Tasked.Domain.Common;
using Tasked.Domain.Tasks;

namespace Tasked.Application.Tests.Tasks;

public sealed class TaskServiceTests
{
    private static readonly Guid Owner = Guid.CreateVersion7();
    private readonly ITaskRepository _repository = Substitute.For<ITaskRepository>();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 5, 12, 0, 0, TimeSpan.Zero));
    private readonly TaskService _service;

    public TaskServiceTests() => _service = new TaskService(_repository, _time);

    private static TaskItem Stored(Guid? owner = null, int version = 2, string dueDate = "2026-12-20") =>
        TaskItem.Rehydrate(Guid.CreateVersion7(), owner ?? Owner, "Stored", null, TaskItemStatus.NotStarted,
            DateOnly.Parse(dueDate, System.Globalization.CultureInfo.InvariantCulture),
            new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 11, 2, 0, 0, 0, TimeSpan.Zero), version);

    private static TaskDraft Draft(string? dueDate = "2026-12-10") => new("Title", null, null, dueDate);

    [Fact]
    public async Task Create_persists_a_new_task_for_the_owner()
    {
        var result = await _service.CreateAsync(Owner, new CreateTaskCommand(Draft(), [], null), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Value.OwnerId.ShouldBe(Owner);
        result.Value.CreatedAt.ShouldBe(_time.GetUtcNow());
        result.Value.Id.Version.ShouldBe(7);
        await _repository.Received(1).AddAsync(result.Value, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_with_invalid_draft_persists_nothing()
    {
        var result = await _service.CreateAsync(Owner, new CreateTaskCommand(Draft(dueDate: "2026-12-01"), [], null), TestContext.Current.CancellationToken);

        result.Error!.Code.ShouldBe(ErrorCodes.ValidationFailed);
        await _repository.DidNotReceiveWithAnyArgs().AddAsync(default!, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task L_01_Create_uses_the_callers_local_date()
    {
        _time.SetUtcNow(new DateTimeOffset(2026, 12, 6, 2, 0, 0, TimeSpan.Zero)); // still Dec 5 in New York

        var utc = await _service.CreateAsync(Owner, new CreateTaskCommand(Draft("2026-12-05"), [], null), TestContext.Current.CancellationToken);
        var local = await _service.CreateAsync(Owner, new CreateTaskCommand(Draft("2026-12-05"), [], "America/New_York"), TestContext.Current.CancellationToken);

        utc.IsSuccess.ShouldBeFalse();
        local.IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task BR_T_15_Create_with_unknown_time_zone_is_rejected() =>
        (await _service.CreateAsync(Owner, new CreateTaskCommand(Draft(), [], "Nowhere/Land"), TestContext.Current.CancellationToken))
            .Error!.Code.ShouldBe(ErrorCodes.InvalidTimeZone);

    [Fact]
    public async Task BR_T_12_Create_with_read_only_fields_is_rejected()
    {
        var result = await _service.CreateAsync(Owner, new CreateTaskCommand(Draft(), ["id", "etag"], null), TestContext.Current.CancellationToken);

        result.Error!.Code.ShouldBe(ErrorCodes.ReadOnlyField);
        result.Error.FieldErrors.Keys.ShouldBe(["id", "etag"], ignoreOrder: true);
    }

    [Fact]
    public async Task BR_T_09_Get_of_a_missing_or_foreign_task_is_not_found()
    {
        var id = Guid.CreateVersion7();
        _repository.GetAsync(Owner, id, Arg.Any<CancellationToken>()).Returns((TaskItem?)null);

        var result = await _service.GetAsync(Owner, id, TestContext.Current.CancellationToken);

        result.Error!.Code.ShouldBe(ErrorCodes.TaskNotFound);
        result.Error.Kind.ShouldBe(ErrorKind.NotFound);
    }

    [Fact]
    public async Task Get_returns_the_owned_task()
    {
        var task = Stored();
        _repository.GetAsync(Owner, task.Id, Arg.Any<CancellationToken>()).Returns(task);

        (await _service.GetAsync(Owner, task.Id, TestContext.Current.CancellationToken)).Value.ShouldBeSameAs(task);
    }

    [Fact]
    public async Task List_asks_for_one_extra_item_to_detect_the_next_page()
    {
        var query = TaskQueryParser.Parse(null, null, 0, 2).Value;
        _repository.ListAsync(Owner, query, Arg.Any<CancellationToken>()).Returns([Stored(), Stored(), Stored()]);

        var page = await _service.ListAsync(Owner, query, TestContext.Current.CancellationToken);

        page.Items.Count.ShouldBe(2);
        page.HasMore.ShouldBeTrue();
    }

    [Fact]
    public async Task List_without_extra_item_has_no_next_page()
    {
        var query = TaskQueryParser.Parse(null, null, 0, 2).Value;
        _repository.ListAsync(Owner, query, Arg.Any<CancellationToken>()).Returns([Stored()]);

        (await _service.ListAsync(Owner, query, TestContext.Current.CancellationToken)).HasMore.ShouldBeFalse();
    }

    [Fact]
    public async Task Update_applies_the_patch_and_saves_with_the_previous_version()
    {
        var task = Stored(version: 2);
        _repository.GetAsync(Owner, task.Id, Arg.Any<CancellationToken>()).Returns(task);
        _repository.UpdateAsync(task, 2, Arg.Any<CancellationToken>()).Returns(true);

        var result = await _service.UpdateAsync(Owner, task.Id, Update(new TaskPatch { Status = Optional.Of<string?>("completed") }), TestContext.Current.CancellationToken);

        result.Value.Status.ShouldBe(TaskItemStatus.Completed);
        result.Value.Version.ShouldBe(3);
        await _repository.Received(1).UpdateAsync(task, 2, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task BR_T_09_Update_of_a_missing_task_is_not_found()
    {
        var result = await _service.UpdateAsync(Owner, Guid.CreateVersion7(), Update(new TaskPatch()), TestContext.Current.CancellationToken);

        result.Error!.Code.ShouldBe(ErrorCodes.TaskNotFound);
    }

    [Fact]
    public async Task BR_T_10_Update_with_a_stale_if_match_is_a_precondition_failure()
    {
        var task = Stored(version: 5);
        _repository.GetAsync(Owner, task.Id, Arg.Any<CancellationToken>()).Returns(task);

        var result = await _service.UpdateAsync(Owner, task.Id, Update(new TaskPatch(), expectedVersion: 4), TestContext.Current.CancellationToken);

        result.Error!.Code.ShouldBe(ErrorCodes.PreconditionFailed);
        await _repository.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task BR_T_10_Concurrent_write_detected_by_the_repository_is_a_precondition_failure()
    {
        var task = Stored(version: 5);
        _repository.GetAsync(Owner, task.Id, Arg.Any<CancellationToken>()).Returns(task);
        _repository.UpdateAsync(task, 5, Arg.Any<CancellationToken>()).Returns(false);

        var result = await _service.UpdateAsync(Owner, task.Id, Update(new TaskPatch { Title = Optional.Of<string?>("x") }), TestContext.Current.CancellationToken);

        result.Error!.Code.ShouldBe(ErrorCodes.PreconditionFailed);
    }

    [Fact]
    public async Task BR_T_12_Read_only_field_with_a_different_value_is_rejected()
    {
        var task = Stored();
        _repository.GetAsync(Owner, task.Id, Arg.Any<CancellationToken>()).Returns(task);

        var result = await _service.UpdateAsync(Owner, task.Id,
            Update(new TaskPatch(), readOnly: new Dictionary<string, string?> { ["ownerId"] = Guid.CreateVersion7().ToString() }),
            TestContext.Current.CancellationToken);

        result.Error!.Code.ShouldBe(ErrorCodes.ReadOnlyField);
        result.Error.FieldErrors.ShouldContainKey("ownerId");
    }

    [Fact]
    public async Task BR_T_12_Read_only_fields_matching_the_current_values_are_accepted()
    {
        var task = Stored(version: 2);
        _repository.GetAsync(Owner, task.Id, Arg.Any<CancellationToken>()).Returns(task);
        _repository.UpdateAsync(task, 2, Arg.Any<CancellationToken>()).Returns(true);

        var readOnly = new Dictionary<string, string?>
        {
            ["id"] = task.Id.ToString().ToUpperInvariant(),
            ["ownerId"] = task.OwnerId.ToString(),
            ["createdAt"] = "2026-11-01T00:00:00Z",
            ["updatedAt"] = "2026-11-02T00:00:00+00:00",
            ["etag"] = "\"2\"",
        };

        var result = await _service.UpdateAsync(Owner, task.Id, Update(new TaskPatch { Title = Optional.Of<string?>("x") }, readOnly: readOnly), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue(result.Error?.Message);
    }

    [Fact]
    public async Task Invalid_patch_is_not_saved()
    {
        var task = Stored();
        _repository.GetAsync(Owner, task.Id, Arg.Any<CancellationToken>()).Returns(task);

        var result = await _service.UpdateAsync(Owner, task.Id, Update(new TaskPatch { Title = Optional.Of<string?>("") }), TestContext.Current.CancellationToken);

        result.Error!.Code.ShouldBe(ErrorCodes.ValidationFailed);
        await _repository.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task BR_T_13_Delete_always_succeeds_and_is_scoped_to_the_owner()
    {
        var id = Guid.CreateVersion7();

        await _service.DeleteAsync(Owner, id, TestContext.Current.CancellationToken);

        await _repository.Received(1).DeleteAsync(Owner, id, Arg.Any<CancellationToken>());
    }

    private static UpdateTaskCommand Update(TaskPatch patch, int? expectedVersion = null, IReadOnlyDictionary<string, string?>? readOnly = null) =>
        new(patch, readOnly ?? new Dictionary<string, string?>(), expectedVersion, null);
}
