using Tasked.Application.Tasks.Filtering;
using Tasked.Domain.Common;

namespace Tasked.Application.Tasks;

/// <summary>Validates the list query parameters (filter, orderby, skip, maxpagesize).</summary>
public static class TaskQueryParser
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    private static readonly Dictionary<string, TaskSort> Sorts = new(StringComparer.Ordinal)
    {
        ["dueDate asc"] = new(TaskSortField.DueDate, SortDirection.Ascending),
        ["dueDate desc"] = new(TaskSortField.DueDate, SortDirection.Descending),
        ["createdAt asc"] = new(TaskSortField.CreatedAt, SortDirection.Ascending),
        ["createdAt desc"] = new(TaskSortField.CreatedAt, SortDirection.Descending),
        ["title asc"] = new(TaskSortField.Title, SortDirection.Ascending),
        ["title desc"] = new(TaskSortField.Title, SortDirection.Descending),
    };

    public static Result<TaskQuery> Parse(string? filter, string? orderby, int? skip, int? maxPageSize)
    {
        FilterNode? filterNode = null;
        if (filter is not null)
        {
            var parsed = FilterParser.Parse(filter);
            if (!parsed.IsSuccess)
            {
                return parsed.Error!;
            }

            filterNode = parsed.Value;
        }

        var sort = Sorts["dueDate asc"];
        if (orderby is not null && !Sorts.TryGetValue(orderby, out sort))
        {
            return Invalid($"Unsupported orderby '{orderby}'. Supported values: {string.Join(", ", Sorts.Keys)}.");
        }

        if (skip is < 0)
        {
            return Invalid("skip must be 0 or greater.");
        }

        if (maxPageSize is < 1 or > MaxPageSize)
        {
            return Invalid($"maxpagesize must be between 1 and {MaxPageSize}.");
        }

        return new TaskQuery(filterNode, sort, skip ?? 0, maxPageSize ?? DefaultPageSize);
    }

    private static Error Invalid(string message) => Error.Validation(ErrorCodes.InvalidQueryParameter, message);
}
