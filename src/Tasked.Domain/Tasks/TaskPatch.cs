using Tasked.Domain.Common;

namespace Tasked.Domain.Tasks;

/// <summary>JSON Merge Patch for a task: absent fields stay unchanged, null clears optional fields (TR-56).</summary>
public sealed record TaskPatch
{
    public Optional<string?> Title { get; init; }

    public Optional<string?> Description { get; init; }

    public Optional<string?> Status { get; init; }

    public Optional<string?> DueDate { get; init; }
}
