using Tasked.Application.Tasks;
using Tasked.Domain.Tasks;

namespace Tasked.Application.Abstractions;

/// <summary>Task persistence. Every operation is scoped to an owner (TR-33).</summary>
public interface ITaskRepository
{
    Task<TaskItem?> GetAsync(Guid ownerId, Guid id, CancellationToken cancellationToken);

    /// <summary>Returns up to <c>query.MaxPageSize + 1</c> items, so the caller can tell whether another page exists.</summary>
    Task<IReadOnlyList<TaskItem>> ListAsync(Guid ownerId, TaskQuery query, CancellationToken cancellationToken);

    Task AddAsync(TaskItem task, CancellationToken cancellationToken);

    /// <summary>Saves <paramref name="task"/> only if the stored version still equals <paramref name="expectedVersion"/> (TR-32).</summary>
    /// <returns><c>false</c> when the task changed or disappeared in the meantime.</returns>
    Task<bool> UpdateAsync(TaskItem task, int expectedVersion, CancellationToken cancellationToken);

    Task DeleteAsync(Guid ownerId, Guid id, CancellationToken cancellationToken);
}
