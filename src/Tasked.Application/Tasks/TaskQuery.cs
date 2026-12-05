using Tasked.Application.Tasks.Filtering;

namespace Tasked.Application.Tasks;

/// <summary>A validated list query: filter, sort and paging.</summary>
public sealed record TaskQuery(FilterNode? Filter, TaskSort Sort, int Skip, int MaxPageSize);

/// <summary>Sort order. Ties are always broken by id for stable paging.</summary>
public sealed record TaskSort(TaskSortField Field, SortDirection Direction);

public enum TaskSortField
{
    DueDate,
    CreatedAt,
    Title,
}

public enum SortDirection
{
    Ascending,
    Descending,
}

/// <summary>A page of tasks.</summary>
public sealed record TaskPage(IReadOnlyList<Domain.Tasks.TaskItem> Items, bool HasMore);
