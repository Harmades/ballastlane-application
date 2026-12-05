using System.Globalization;
using Tasked.Domain.Common;

namespace Tasked.Domain.Tasks;

/// <summary>Field rules for tasks (specs/business-rules.md, BR-T-01 to BR-T-08).</summary>
internal static class TaskRules
{
    public const int TitleMaxLength = 200;
    public const int DescriptionMaxLength = 2000;

    public static string? Title(string? value, ValidationErrors errors)
    {
        var title = value?.Trim();
        if (string.IsNullOrEmpty(title))
        {
            errors.Add("title", "Title is required.");
            return null;
        }

        if (title.Length > TitleMaxLength)
        {
            errors.Add("title", $"Title must be at most {TitleMaxLength} characters.");
            return null;
        }

        return title;
    }

    public static string? Description(string? value, ValidationErrors errors)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (value.Length > DescriptionMaxLength)
        {
            errors.Add("description", $"Description must be at most {DescriptionMaxLength} characters.");
        }

        return value;
    }

    public static TaskItemStatus? Status(string? value, ValidationErrors errors)
    {
        if (TaskItemStatusNames.TryParse(value, out var status))
        {
            return status;
        }

        errors.Add("status", $"Status must be one of: {string.Join(", ", TaskItemStatusNames.All)}.");
        return null;
    }

    public static DateOnly? DueDate(string? value, ValidationErrors errors)
    {
        if (string.IsNullOrEmpty(value))
        {
            errors.Add("dueDate", "Due date is required.");
            return null;
        }

        if (!DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            errors.Add("dueDate", "Due date must be a valid date (YYYY-MM-DD).");
            return null;
        }

        return date;
    }

    public static void NotInThePast(DateOnly dueDate, DateOnly today, ValidationErrors errors)
    {
        if (dueDate < today)
        {
            errors.Add("dueDate", "Due date must be today or later.");
        }
    }
}
