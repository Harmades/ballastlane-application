using Tasked.Domain.Common;
using Tasked.Domain.Tasks;

namespace Tasked.Domain.Tests.Tasks;

public sealed class TaskItemCreateTests
{
    private static readonly DateOnly Today = new(2026, 12, 5);
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid Owner = Guid.CreateVersion7();

    private static Result<TaskItem> Create(
        string? title = "Prepare Q1 budget",
        string? description = null,
        string? status = null,
        string? dueDate = "2026-12-20") =>
        TaskItem.Create(Guid.CreateVersion7(), Owner, new TaskDraft(title, description, status, dueDate), Today, Now);

    private static void ShouldFailOn(Result<TaskItem> result, string field)
    {
        result.IsSuccess.ShouldBeFalse();
        result.Error!.Code.ShouldBe(ErrorCodes.ValidationFailed);
        result.Error.FieldErrors.ShouldContainKey(field);
    }

    [Fact]
    public void Valid_draft_creates_a_task_owned_by_the_caller()
    {
        var result = Create(description: "Share with finance", status: "inProgress");

        result.IsSuccess.ShouldBeTrue();
        var task = result.Value;
        task.OwnerId.ShouldBe(Owner);
        task.Title.ShouldBe("Prepare Q1 budget");
        task.Description.ShouldBe("Share with finance");
        task.Status.ShouldBe(TaskItemStatus.InProgress);
        task.DueDate.ShouldBe(new DateOnly(2026, 12, 20));
        task.CreatedAt.ShouldBe(Now);
        task.UpdatedAt.ShouldBe(Now);
        task.Version.ShouldBe(1);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void BR_T_01_Title_is_required(string? title) => ShouldFailOn(Create(title: title), "title");

    [Fact]
    public void BR_T_02_Title_is_stored_trimmed() => Create(title: "  Book flights  ").Value.Title.ShouldBe("Book flights");

    [Fact]
    public void BR_T_03_Title_longer_than_200_characters_is_rejected() => ShouldFailOn(Create(title: new string('a', 201)), "title");

    [Fact]
    public void BR_T_03_Title_of_200_characters_after_trimming_is_accepted() =>
        Create(title: "  " + new string('a', 200) + "  ").IsSuccess.ShouldBeTrue();

    [Fact]
    public void BR_T_04_Description_longer_than_2000_characters_is_rejected() =>
        ShouldFailOn(Create(description: new string('d', 2001)), "description");

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void BR_T_04_Blank_description_is_stored_as_null(string description) =>
        Create(description: description).Value.Description.ShouldBeNull();

    [Fact]
    public void BR_T_05_Status_defaults_to_not_started() => Create(status: null).Value.Status.ShouldBe(TaskItemStatus.NotStarted);

    [Theory]
    [InlineData("done")]
    [InlineData("Completed")]
    [InlineData("")]
    public void BR_T_06_Unknown_status_is_rejected(string status) => ShouldFailOn(Create(status: status), "status");

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void BR_T_07_Due_date_is_required_on_create(string? dueDate) => ShouldFailOn(Create(dueDate: dueDate), "dueDate");

    [Theory]
    [InlineData("2026-13-01")]
    [InlineData("20-12-2026")]
    [InlineData("2026-12-20T00:00:00Z")]
    public void BR_T_07_Due_date_must_be_a_calendar_date(string dueDate) => ShouldFailOn(Create(dueDate: dueDate), "dueDate");

    [Fact]
    public void BR_T_07_Due_date_in_the_past_is_rejected() => ShouldFailOn(Create(dueDate: "2026-12-04"), "dueDate");

    [Fact]
    public void BR_T_07_Due_date_today_is_accepted() => Create(dueDate: "2026-12-05").IsSuccess.ShouldBeTrue();

    [Fact]
    public void BR_T_14_All_validation_failures_are_reported_together()
    {
        var result = Create(title: "", description: new string('d', 2001), status: "nope", dueDate: "2020-01-01");

        result.Error!.FieldErrors.Keys.ShouldBe(["title", "description", "status", "dueDate"], ignoreOrder: true);
    }

    [Theory]
    [InlineData("2026-12-04", TaskItemStatus.NotStarted, true)]
    [InlineData("2026-12-04", TaskItemStatus.InProgress, true)]
    [InlineData("2026-12-04", TaskItemStatus.Completed, false)]
    [InlineData("2026-12-05", TaskItemStatus.NotStarted, false)]
    public void BR_T_11_Task_is_overdue_when_past_due_and_not_completed(string dueDate, TaskItemStatus status, bool expected)
    {
        var task = TaskItem.Rehydrate(Guid.CreateVersion7(), Owner, "t", null, status, DateOnly.Parse(dueDate, System.Globalization.CultureInfo.InvariantCulture), Now, Now, 1);

        task.IsOverdue(Today).ShouldBe(expected);
    }
}
