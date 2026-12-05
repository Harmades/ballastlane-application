using System.Globalization;
using Tasked.Domain.Common;
using Tasked.Domain.Tasks;

namespace Tasked.Application.Tasks.Filtering;

/// <summary>
/// Recursive-descent parser for the OData filter subset in api-conventions.md § Filtering (TR-58).
/// Precedence (high to low): ( ) &gt; not &gt; comparison &gt; and &gt; or. Names and operators are case-sensitive.
/// </summary>
public sealed class FilterParser
{
    public const int MaxLength = 1024;
    public const int MaxComparisons = 10;

    private static readonly Dictionary<string, FilterField> Fields = new(StringComparer.Ordinal)
    {
        ["status"] = FilterField.Status,
        ["dueDate"] = FilterField.DueDate,
        ["createdAt"] = FilterField.CreatedAt,
        ["updatedAt"] = FilterField.UpdatedAt,
    };

    private static readonly Dictionary<string, ComparisonOperator> Operators = new(StringComparer.Ordinal)
    {
        ["eq"] = ComparisonOperator.Eq,
        ["ne"] = ComparisonOperator.Ne,
        ["gt"] = ComparisonOperator.Gt,
        ["ge"] = ComparisonOperator.Ge,
        ["lt"] = ComparisonOperator.Lt,
        ["le"] = ComparisonOperator.Le,
    };

    private static readonly string[] DateTimeFormats =
    [
        "yyyy-MM-dd'T'HH:mm:ss'Z'",
        "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'",
    ];

    private readonly List<FilterToken> _tokens;
    private int _index;
    private int _comparisons;
    private string? _error;

    private FilterParser(List<FilterToken> tokens) => _tokens = tokens;

    private FilterToken Current => _tokens[_index];

    public static Result<FilterNode> Parse(string filter)
    {
        ArgumentNullException.ThrowIfNull(filter);

        if (filter.Length > MaxLength)
        {
            return Invalid($"The filter must be at most {MaxLength} characters.");
        }

        if (string.IsNullOrWhiteSpace(filter))
        {
            return Invalid("The filter expression is empty.");
        }

        if (!FilterTokenizer.TryTokenize(filter, out var tokens, out var tokenError))
        {
            return Invalid(tokenError!);
        }

        var parser = new FilterParser(tokens);
        var node = parser.ParseOr();
        if (node is not null && parser.Current.Kind != FilterTokenKind.End)
        {
            parser.Fail($"Unexpected '{parser.Current.Text}' at position {parser.Current.Position}. Expected 'and', 'or' or the end of the filter.");
        }

        return parser._error is null ? node! : Invalid(parser._error);
    }

    private static Error Invalid(string message) => Error.Validation(ErrorCodes.InvalidQueryParameter, $"Invalid filter: {message}");

    private FilterNode? ParseOr()
    {
        var left = ParseAnd();
        while (left is not null && IsWord("or"))
        {
            _index++;
            var right = ParseAnd();
            left = right is null ? null : new OrNode(left, right);
        }

        return left;
    }

    private FilterNode? ParseAnd()
    {
        var left = ParseUnary();
        while (left is not null && IsWord("and"))
        {
            _index++;
            var right = ParseUnary();
            left = right is null ? null : new AndNode(left, right);
        }

        return left;
    }

    private FilterNode? ParseUnary()
    {
        if (IsWord("not"))
        {
            _index++;
            var operand = ParseUnary();
            return operand is null ? null : new NotNode(operand);
        }

        return ParsePrimary();
    }

    private FilterNode? ParsePrimary()
    {
        var token = Current;
        if (token.Kind == FilterTokenKind.OpenParen)
        {
            _index++;
            var inner = ParseOr();
            if (inner is null)
            {
                return null;
            }

            if (Current.Kind != FilterTokenKind.CloseParen)
            {
                return Fail($"Expected ')' at position {Current.Position}.");
            }

            _index++;
            return inner;
        }

        if (token.Kind != FilterTokenKind.Word || Operators.ContainsKey(token.Text) || token.Text is "and" or "or" or "not")
        {
            return Fail(token.Kind == FilterTokenKind.End
                ? "Unexpected end of the filter. Expected a field name."
                : $"Expected a field name at position {token.Position} but found '{token.Text}'.");
        }

        return ParseComparison();
    }

    private FilterNode? ParseComparison()
    {
        var fieldToken = Current;
        if (!Fields.TryGetValue(fieldToken.Text, out var field))
        {
            return Fail($"Unknown field '{fieldToken.Text}'. Supported fields: {string.Join(", ", Fields.Keys)}.");
        }

        _index++;
        var opToken = Current;
        if (opToken.Kind != FilterTokenKind.Word || !Operators.TryGetValue(opToken.Text, out var op))
        {
            return Fail(opToken.Kind == FilterTokenKind.End
                ? $"Expected an operator after '{fieldToken.Text}'."
                : $"Unsupported operator '{opToken.Text}' at position {opToken.Position}. Supported: {string.Join(", ", Operators.Keys)}.");
        }

        if (field == FilterField.Status && op is not (ComparisonOperator.Eq or ComparisonOperator.Ne))
        {
            return Fail("The status field supports only 'eq' and 'ne'.");
        }

        _index++;
        var value = ParseLiteral(field, fieldToken.Text, Current);
        if (value is null)
        {
            return null;
        }

        _index++;
        if (++_comparisons > MaxComparisons)
        {
            return Fail($"The filter may contain at most {MaxComparisons} comparisons.");
        }

        return new ComparisonNode(field, op, value);
    }

    private object? ParseLiteral(FilterField field, string fieldName, FilterToken token)
    {
        if (token.Kind == FilterTokenKind.End)
        {
            return Fail($"Expected a value after the operator for '{fieldName}'.");
        }

        switch (field)
        {
            case FilterField.Status:
                if (token.Kind != FilterTokenKind.String)
                {
                    return Fail($"'status' expects a quoted value, for example 'completed', at position {token.Position}.");
                }

                return TaskItemStatusNames.TryParse(token.Text, out var status)
                    ? status
                    : Fail($"Unknown status '{token.Text}'. Supported: {string.Join(", ", TaskItemStatusNames.All)}.");

            case FilterField.DueDate:
                return token.Kind == FilterTokenKind.Word
                    && DateOnly.TryParseExact(token.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                        ? date
                        : Fail($"'dueDate' expects an unquoted date (YYYY-MM-DD) at position {token.Position}.");

            default:
                return token.Kind == FilterTokenKind.Word
                    && DateTimeOffset.TryParseExact(token.Text, DateTimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var instant)
                        ? instant
                        : Fail($"'{fieldName}' expects an unquoted UTC date-time (YYYY-MM-DDThh:mm:ssZ) at position {token.Position}.");
        }
    }

    private bool IsWord(string keyword) => Current.Kind == FilterTokenKind.Word && Current.Text == keyword;

    private FilterNode? Fail(string message)
    {
        _error ??= message;
        return null;
    }
}
