using System.Globalization;
using Tasked.Domain.Common;
using Tasked.Domain.Tasks;

namespace Tasked.Application.Tasks;

/// <summary>BR-T-12: read-only fields may be sent only with their current value.</summary>
internal static class ReadOnlyFields
{
    public static Error? CheckCreate(IReadOnlyCollection<string> sent)
    {
        if (sent.Count == 0)
        {
            return null;
        }

        return Error.Validation(
            ErrorCodes.ReadOnlyField,
            $"Read-only fields cannot be set: {string.Join(", ", sent)}.",
            sent.ToDictionary(f => f, f => new[] { $"'{f}' is read-only." }, StringComparer.Ordinal));
    }

    public static Error? CheckUpdate(TaskItem task, IReadOnlyDictionary<string, string?> sent)
    {
        var mismatched = sent.Where(field => !Matches(task, field.Key, field.Value)).Select(field => field.Key).ToArray();
        return mismatched.Length == 0 ? null : CheckCreate(mismatched);
    }

    private static bool Matches(TaskItem task, string field, string? value) => field switch
    {
        "id" => Guid.TryParse(value, out var id) && id == task.Id,
        "ownerId" => Guid.TryParse(value, out var owner) && owner == task.OwnerId,
        "createdAt" => SameInstant(value, task.CreatedAt),
        "updatedAt" => SameInstant(value, task.UpdatedAt),
        "etag" => value == ETag.Of(task),
        _ => false,
    };

    private static bool SameInstant(string? value, DateTimeOffset expected) =>
        DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var actual) && actual == expected;
}
