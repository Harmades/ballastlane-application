namespace Tasked.Domain.Tasks;

/// <summary>Raw input for creating a task. Validated by <see cref="TaskItem.Create"/>.</summary>
public sealed record TaskDraft(string? Title, string? Description, string? Status, string? DueDate);
