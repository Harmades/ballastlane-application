using Tasked.Domain.Tasks;

namespace Tasked.Application.Tasks;

/// <summary>Create request: the draft, the names of any read-only fields that were sent (BR-T-12) and the caller's time zone.</summary>
public sealed record CreateTaskCommand(TaskDraft Draft, IReadOnlyCollection<string> ReadOnlyFieldsSent, string? TimeZone);

/// <summary>
/// Update request: the merge patch, read-only fields as sent (raw JSON string values, BR-T-12),
/// the version from If-Match if any (BR-T-10) and the caller's time zone.
/// </summary>
public sealed record UpdateTaskCommand(
    TaskPatch Patch,
    IReadOnlyDictionary<string, string?> ReadOnlyFieldsSent,
    int? ExpectedVersion,
    string? TimeZone);
