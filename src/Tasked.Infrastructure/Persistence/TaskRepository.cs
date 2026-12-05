using Npgsql;
using NpgsqlTypes;
using Tasked.Application.Abstractions;
using Tasked.Application.Tasks;
using Tasked.Domain.Tasks;

namespace Tasked.Infrastructure.Persistence;

/// <summary>Tasks in PostgreSQL with hand-written SQL (TR-11). Every statement filters by owner (TR-33).</summary>
public sealed class TaskRepository(NpgsqlDataSource dataSource) : ITaskRepository
{
    private const string Columns = "id, owner_id, title, description, status, due_date, created_at, updated_at, version";

    private static readonly Dictionary<TaskSortField, string> SortColumns = new()
    {
        [TaskSortField.DueDate] = "due_date",
        [TaskSortField.CreatedAt] = "created_at",
        [TaskSortField.Title] = "title",
    };

    public async Task<TaskItem?> GetAsync(Guid ownerId, Guid id, CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand($"SELECT {Columns} FROM tasks WHERE id = @id AND owner_id = @owner_id");
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("owner_id", ownerId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
    }

    public async Task<IReadOnlyList<TaskItem>> ListAsync(Guid ownerId, TaskQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        await using var command = dataSource.CreateCommand();
        command.Parameters.AddWithValue("owner_id", ownerId);
        var where = "owner_id = @owner_id";
        if (query.Filter is not null)
        {
            where += " AND " + FilterSqlBuilder.Build(query.Filter, command.Parameters);
        }

        var direction = query.Sort.Direction == SortDirection.Descending ? "DESC" : "ASC";
        command.CommandText = $"""
            SELECT {Columns} FROM tasks
            WHERE {where}
            ORDER BY {SortColumns[query.Sort.Field]} {direction}, id ASC
            OFFSET @skip LIMIT @take
            """;
        command.Parameters.AddWithValue("skip", query.Skip);
        command.Parameters.AddWithValue("take", query.MaxPageSize + 1);

        var tasks = new List<TaskItem>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            tasks.Add(Map(reader));
        }

        return tasks;
    }

    public async Task AddAsync(TaskItem task, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(task);

        await using var command = dataSource.CreateCommand($"""
            INSERT INTO tasks ({Columns})
            VALUES (@id, @owner_id, @title, @description, @status, @due_date, @created_at, @updated_at, @version)
            """);
        AddValues(command, task);
        command.Parameters.AddWithValue("created_at", task.CreatedAt.ToUniversalTime());
        command.Parameters.AddWithValue("version", task.Version);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<bool> UpdateAsync(TaskItem task, int expectedVersion, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(task);

        await using var command = dataSource.CreateCommand("""
            UPDATE tasks
            SET title = @title, description = @description, status = @status, due_date = @due_date,
                updated_at = @updated_at, version = version + 1
            WHERE id = @id AND owner_id = @owner_id AND version = @expected_version
            """);
        AddValues(command, task);
        command.Parameters.AddWithValue("expected_version", expectedVersion);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public async Task DeleteAsync(Guid ownerId, Guid id, CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand("DELETE FROM tasks WHERE id = @id AND owner_id = @owner_id");
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("owner_id", ownerId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static void AddValues(NpgsqlCommand command, TaskItem task)
    {
        command.Parameters.AddWithValue("id", task.Id);
        command.Parameters.AddWithValue("owner_id", task.OwnerId);
        command.Parameters.AddWithValue("title", task.Title);
        command.Parameters.Add(new NpgsqlParameter("description", NpgsqlDbType.Varchar) { Value = (object?)task.Description ?? DBNull.Value });
        command.Parameters.AddWithValue("status", task.Status.ToName());
        command.Parameters.AddWithValue("due_date", task.DueDate);
        command.Parameters.AddWithValue("updated_at", task.UpdatedAt.ToUniversalTime());
    }

    private static TaskItem Map(NpgsqlDataReader reader)
    {
        // The CHECK constraint on tasks.status guarantees a known value.
        if (!TaskItemStatusNames.TryParse(reader.GetString(4), out var status))
        {
            throw new InvalidOperationException($"Unknown task status '{reader.GetString(4)}' in the database.");
        }

        return TaskItem.Rehydrate(
            id: reader.GetGuid(0),
            ownerId: reader.GetGuid(1),
            title: reader.GetString(2),
            description: reader.IsDBNull(3) ? null : reader.GetString(3),
            status: status,
            dueDate: reader.GetFieldValue<DateOnly>(5),
            createdAt: reader.GetFieldValue<DateTimeOffset>(6),
            updatedAt: reader.GetFieldValue<DateTimeOffset>(7),
            version: reader.GetInt32(8));
    }
}
