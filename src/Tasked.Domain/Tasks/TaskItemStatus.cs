using System.Diagnostics.CodeAnalysis;

namespace Tasked.Domain.Tasks;

/// <summary>Status of a task (extensible enum on the wire: notStarted, inProgress, completed).</summary>
public enum TaskItemStatus
{
    NotStarted,
    InProgress,
    Completed,
}

/// <summary>Wire names of <see cref="TaskItemStatus"/>. Parsing is case-sensitive.</summary>
public static class TaskItemStatusNames
{
    public const string NotStarted = "notStarted";
    public const string InProgress = "inProgress";
    public const string Completed = "completed";

    public static IReadOnlyList<string> All { get; } = [NotStarted, InProgress, Completed];

    public static string ToName(this TaskItemStatus status) => status switch
    {
        TaskItemStatus.NotStarted => NotStarted,
        TaskItemStatus.InProgress => InProgress,
        TaskItemStatus.Completed => Completed,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
    };

    public static bool TryParse([NotNullWhen(true)] string? value, out TaskItemStatus status)
    {
        (var ok, status) = value switch
        {
            NotStarted => (true, TaskItemStatus.NotStarted),
            InProgress => (true, TaskItemStatus.InProgress),
            Completed => (true, TaskItemStatus.Completed),
            _ => (false, default),
        };
        return ok;
    }
}
