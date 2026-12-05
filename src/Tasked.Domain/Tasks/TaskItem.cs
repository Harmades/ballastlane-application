using Tasked.Domain.Common;

namespace Tasked.Domain.Tasks;

/// <summary>A personal task. Named TaskItem to avoid clashing with System.Threading.Tasks.Task (TR-26).</summary>
public sealed class TaskItem
{
    private TaskItem(
        Guid id,
        Guid ownerId,
        string title,
        string? description,
        TaskItemStatus status,
        DateOnly dueDate,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt,
        int version)
    {
        Id = id;
        OwnerId = ownerId;
        Title = title;
        Description = description;
        Status = status;
        DueDate = dueDate;
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
        Version = version;
    }

    public Guid Id { get; }

    public Guid OwnerId { get; }

    public string Title { get; private set; }

    public string? Description { get; private set; }

    public TaskItemStatus Status { get; private set; }

    public DateOnly DueDate { get; private set; }

    public DateTimeOffset CreatedAt { get; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Optimistic concurrency version; the ETag is derived from it (BR-T-10).</summary>
    public int Version { get; private set; }

    /// <summary>Creates a task, enforcing BR-T-01 to BR-T-07 and reporting all failures together (BR-T-14).</summary>
    /// <param name="today">The current date in the caller's time zone (BR-T-07).</param>
    public static Result<TaskItem> Create(Guid id, Guid ownerId, TaskDraft draft, DateOnly today, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(draft);

        var errors = new ValidationErrors();
        var title = TaskRules.Title(draft.Title, errors);
        var description = TaskRules.Description(draft.Description, errors);
        var status = draft.Status is null ? TaskItemStatus.NotStarted : TaskRules.Status(draft.Status, errors);
        var dueDate = TaskRules.DueDate(draft.DueDate, errors);
        if (dueDate is { } date)
        {
            TaskRules.NotInThePast(date, today, errors);
        }

        if (errors.HasErrors)
        {
            return errors.ToError();
        }

        return new TaskItem(id, ownerId, title!, description, status!.Value, dueDate!.Value, now, now, 1);
    }

    /// <summary>Rebuilds a task from storage. Rules are not re-validated (stored data is trusted).</summary>
    public static TaskItem Rehydrate(
        Guid id,
        Guid ownerId,
        string title,
        string? description,
        TaskItemStatus status,
        DateOnly dueDate,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt,
        int version) =>
        new(id, ownerId, title, description, status, dueDate, createdAt, updatedAt, version);

    /// <summary>Applies a merge patch. On failure nothing changes (BR-T-14). A changed due date must not be in the past (BR-T-08).</summary>
    public Result Apply(TaskPatch patch, DateOnly today, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(patch);

        var errors = new ValidationErrors();
        var title = patch.Title.HasValue ? TaskRules.Title(patch.Title.Value, errors) : Title;
        var description = patch.Description.HasValue ? TaskRules.Description(patch.Description.Value, errors) : Description;
        var status = patch.Status.HasValue ? TaskRules.Status(patch.Status.Value, errors) : Status;
        var dueDate = patch.DueDate.HasValue ? TaskRules.DueDate(patch.DueDate.Value, errors) : DueDate;
        if (dueDate is { } date && date != DueDate)
        {
            TaskRules.NotInThePast(date, today, errors);
        }

        if (errors.HasErrors)
        {
            return errors.ToError();
        }

        Title = title!;
        Description = description;
        Status = status!.Value;
        DueDate = dueDate!.Value;
        UpdatedAt = now;
        Version++;
        return Result.Success();
    }

    /// <summary>Overdue: due before today and not completed (BR-T-11).</summary>
    public bool IsOverdue(DateOnly today) => DueDate < today && Status != TaskItemStatus.Completed;
}
