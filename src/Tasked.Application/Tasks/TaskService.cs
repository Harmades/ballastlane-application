using Tasked.Application.Abstractions;
using Tasked.Domain.Common;
using Tasked.Domain.Tasks;

namespace Tasked.Application.Tasks;

/// <summary>Use cases for the caller's tasks (BR-T-01 to BR-T-15).</summary>
public sealed class TaskService(ITaskRepository repository, TimeProvider time)
{
    public async Task<TaskPage> ListAsync(Guid ownerId, TaskQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var items = await repository.ListAsync(ownerId, query, cancellationToken);
        var hasMore = items.Count > query.MaxPageSize;
        return new TaskPage(hasMore ? items.Take(query.MaxPageSize).ToArray() : items, hasMore);
    }

    public async Task<Result<TaskItem>> GetAsync(Guid ownerId, Guid id, CancellationToken cancellationToken)
    {
        var task = await repository.GetAsync(ownerId, id, cancellationToken);
        return task is null ? NotFound(id) : task;
    }

    public async Task<Result<TaskItem>> CreateAsync(Guid ownerId, CreateTaskCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (ReadOnlyFields.CheckCreate(command.ReadOnlyFieldsSent) is { } readOnly)
        {
            return readOnly;
        }

        var today = Today.In(command.TimeZone, time);
        if (!today.IsSuccess)
        {
            return today.Error!;
        }

        var now = time.GetUtcNow();
        var created = TaskItem.Create(Guid.CreateVersion7(now), ownerId, command.Draft, today.Value, now);
        if (!created.IsSuccess)
        {
            return created;
        }

        await repository.AddAsync(created.Value, cancellationToken);
        return created;
    }

    public async Task<Result<TaskItem>> UpdateAsync(Guid ownerId, Guid id, UpdateTaskCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var task = await repository.GetAsync(ownerId, id, cancellationToken);
        if (task is null)
        {
            return NotFound(id);
        }

        if (command.ExpectedVersion is { } expected && expected != task.Version)
        {
            return ModifiedElsewhere();
        }

        if (ReadOnlyFields.CheckUpdate(task, command.ReadOnlyFieldsSent) is { } readOnly)
        {
            return readOnly;
        }

        var today = Today.In(command.TimeZone, time);
        if (!today.IsSuccess)
        {
            return today.Error!;
        }

        var previousVersion = task.Version;
        var applied = task.Apply(command.Patch, today.Value, time.GetUtcNow());
        if (!applied.IsSuccess)
        {
            return applied.Error!;
        }

        var saved = await repository.UpdateAsync(task, previousVersion, cancellationToken);
        return saved ? task : ModifiedElsewhere();
    }

    /// <summary>Idempotent: succeeds whether or not the task exists (BR-T-13).</summary>
    public Task DeleteAsync(Guid ownerId, Guid id, CancellationToken cancellationToken) =>
        repository.DeleteAsync(ownerId, id, cancellationToken);

    private static Error NotFound(Guid id) => Error.NotFound(ErrorCodes.TaskNotFound, $"Task '{id}' was not found.");

    private static Error ModifiedElsewhere() =>
        Error.PreconditionFailed("The task was modified by another request. Reload it and try again.");
}
