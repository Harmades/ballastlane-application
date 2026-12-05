using Tasked.Domain.Common;
using Tasked.Domain.Tasks;

namespace Tasked.Domain.Tests.Tasks;

public sealed class TaskItemUpdateTests
{
    private static readonly DateOnly Today = new(2026, 12, 5);
    private static readonly DateTimeOffset Created = new(2026, 11, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private static TaskItem Existing(string dueDate = "2026-12-20", string? description = "Notes") =>
        TaskItem.Rehydrate(Guid.CreateVersion7(), Guid.CreateVersion7(), "Original", description, TaskItemStatus.NotStarted,
            DateOnly.Parse(dueDate, System.Globalization.CultureInfo.InvariantCulture), Created, Created, 3);

    [Fact]
    public void Absent_fields_are_left_unchanged()
    {
        var task = Existing();

        var result = task.Apply(new TaskPatch { Status = Optional.Of<string?>("completed") }, Today, Now);

        result.IsSuccess.ShouldBeTrue();
        task.Title.ShouldBe("Original");
        task.Description.ShouldBe("Notes");
        task.Status.ShouldBe(TaskItemStatus.Completed);
        task.UpdatedAt.ShouldBe(Now);
        task.CreatedAt.ShouldBe(Created);
    }

    [Fact]
    public void Null_description_clears_it() =>
        Apply(Existing(), new TaskPatch { Description = Optional.Of<string?>(null) }).Description.ShouldBeNull();

    [Theory]
    [InlineData("title")]
    [InlineData("status")]
    [InlineData("dueDate")]
    public void Null_on_a_required_field_is_rejected(string field)
    {
        var patch = field switch
        {
            "title" => new TaskPatch { Title = Optional.Of<string?>(null) },
            "status" => new TaskPatch { Status = Optional.Of<string?>(null) },
            _ => new TaskPatch { DueDate = Optional.Of<string?>(null) },
        };

        var result = Existing().Apply(patch, Today, Now);

        result.Error!.FieldErrors.ShouldContainKey(field);
    }

    [Fact]
    public void BR_T_02_Updated_title_is_trimmed() =>
        Apply(Existing(), new TaskPatch { Title = Optional.Of<string?>("  New title ") }).Title.ShouldBe("New title");

    [Fact]
    public void BR_T_03_Updated_title_longer_than_200_is_rejected() =>
        Existing().Apply(new TaskPatch { Title = Optional.Of<string?>(new string('a', 201)) }, Today, Now)
            .Error!.FieldErrors.ShouldContainKey("title");

    [Fact]
    public void BR_T_05_Completed_task_can_be_reopened()
    {
        var task = Apply(Existing(), new TaskPatch { Status = Optional.Of<string?>("completed") });

        Apply(task, new TaskPatch { Status = Optional.Of<string?>("notStarted") }).Status.ShouldBe(TaskItemStatus.NotStarted);
    }

    [Fact]
    public void BR_T_08_Changing_due_date_to_the_past_is_rejected() =>
        Existing().Apply(new TaskPatch { DueDate = Optional.Of<string?>("2026-12-01") }, Today, Now)
            .Error!.FieldErrors.ShouldContainKey("dueDate");

    [Fact]
    public void BR_T_08_Unchanged_past_due_date_is_allowed()
    {
        var overdue = Existing(dueDate: "2026-11-20");

        var result = overdue.Apply(new TaskPatch { DueDate = Optional.Of<string?>("2026-11-20"), Status = Optional.Of<string?>("completed") }, Today, Now);

        result.IsSuccess.ShouldBeTrue();
        overdue.Status.ShouldBe(TaskItemStatus.Completed);
    }

    [Fact]
    public void BR_T_14_Failed_update_reports_all_errors_and_changes_nothing()
    {
        var task = Existing();

        var result = task.Apply(new TaskPatch
        {
            Title = Optional.Of<string?>(""),
            Status = Optional.Of<string?>("bogus"),
            DueDate = Optional.Of<string?>("2020-01-01"),
        }, Today, Now);

        result.Error!.FieldErrors.Keys.ShouldBe(["title", "status", "dueDate"], ignoreOrder: true);
        task.Title.ShouldBe("Original");
        task.UpdatedAt.ShouldBe(Created);
    }

    [Fact]
    public void Successful_update_increments_the_version() =>
        Apply(Existing(), new TaskPatch { Title = Optional.Of<string?>("x") }).Version.ShouldBe(4);

    private static TaskItem Apply(TaskItem task, TaskPatch patch)
    {
        var result = task.Apply(patch, Today, Now);
        result.IsSuccess.ShouldBeTrue(result.Error?.Message);
        return task;
    }
}
