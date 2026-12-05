namespace Tasked.Application.Tasks.Filtering;

/// <summary>Syntax tree of a parsed <c>filter</c> expression (TR-58).</summary>
public abstract record FilterNode;

/// <summary><c>field op literal</c>. <see cref="Value"/> is a TaskItemStatus, DateOnly or DateTimeOffset matching the field.</summary>
public sealed record ComparisonNode(FilterField Field, ComparisonOperator Operator, object Value) : FilterNode;

public sealed record AndNode(FilterNode Left, FilterNode Right) : FilterNode;

public sealed record OrNode(FilterNode Left, FilterNode Right) : FilterNode;

public sealed record NotNode(FilterNode Operand) : FilterNode;

/// <summary>Fields allowed in filters (allow-list, TR-14).</summary>
public enum FilterField
{
    Status,
    DueDate,
    CreatedAt,
    UpdatedAt,
}

public enum ComparisonOperator
{
    Eq,
    Ne,
    Gt,
    Ge,
    Lt,
    Le,
}
