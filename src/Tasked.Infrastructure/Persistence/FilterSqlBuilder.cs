using System.Globalization;
using Npgsql;
using NpgsqlTypes;
using Tasked.Application.Tasks.Filtering;
using Tasked.Domain.Tasks;

namespace Tasked.Infrastructure.Persistence;

/// <summary>Translates a filter syntax tree into a parameterised SQL condition (TR-14, TR-58). Columns come from an allow-list.</summary>
internal static class FilterSqlBuilder
{
    private static readonly Dictionary<FilterField, string> Columns = new()
    {
        [FilterField.Status] = "status",
        [FilterField.DueDate] = "due_date",
        [FilterField.CreatedAt] = "created_at",
        [FilterField.UpdatedAt] = "updated_at",
    };

    public static string Build(FilterNode node, NpgsqlParameterCollection parameters) => node switch
    {
        AndNode and => $"({Build(and.Left, parameters)} AND {Build(and.Right, parameters)})",
        OrNode or => $"({Build(or.Left, parameters)} OR {Build(or.Right, parameters)})",
        NotNode not => $"(NOT {Build(not.Operand, parameters)})",
        ComparisonNode comparison => Comparison(comparison, parameters),
        _ => throw new ArgumentOutOfRangeException(nameof(node), node, "Unknown filter node."),
    };

    private static string Comparison(ComparisonNode node, NpgsqlParameterCollection parameters)
    {
        var name = "f" + parameters.Count.ToString(CultureInfo.InvariantCulture);
        parameters.Add(node.Value switch
        {
            TaskItemStatus status => new NpgsqlParameter(name, NpgsqlDbType.Varchar) { Value = status.ToName() },
            DateOnly date => new NpgsqlParameter(name, NpgsqlDbType.Date) { Value = date },
            DateTimeOffset instant => new NpgsqlParameter(name, NpgsqlDbType.TimestampTz) { Value = instant.ToUniversalTime() },
            _ => throw new ArgumentOutOfRangeException(nameof(node), node.Value, "Unsupported literal type."),
        });

        return $"{Columns[node.Field]} {Operator(node.Operator)} @{name}";
    }

    private static string Operator(ComparisonOperator op) => op switch
    {
        ComparisonOperator.Eq => "=",
        ComparisonOperator.Ne => "<>",
        ComparisonOperator.Gt => ">",
        ComparisonOperator.Ge => ">=",
        ComparisonOperator.Lt => "<",
        ComparisonOperator.Le => "<=",
        _ => throw new ArgumentOutOfRangeException(nameof(op), op, null),
    };
}
