using Tasked.Application.Tasks.Filtering;
using Tasked.Domain.Common;
using Tasked.Domain.Tasks;

namespace Tasked.Application.Tests.Filtering;

/// <summary>TR-58 and api-conventions.md § Filtering.</summary>
public sealed class FilterParserTests
{
    private static FilterNode Parse(string filter)
    {
        var result = FilterParser.Parse(filter);
        result.IsSuccess.ShouldBeTrue(result.Error?.Message);
        return result.Value;
    }

    private static string Reject(string filter)
    {
        var result = FilterParser.Parse(filter);
        result.IsSuccess.ShouldBeFalse($"'{filter}' should be rejected");
        result.Error!.Code.ShouldBe(ErrorCodes.InvalidQueryParameter);
        return result.Error.Message;
    }

    [Theory]
    [InlineData("status eq 'inProgress'", FilterField.Status, ComparisonOperator.Eq)]
    [InlineData("status ne 'completed'", FilterField.Status, ComparisonOperator.Ne)]
    [InlineData("dueDate lt 2026-12-05", FilterField.DueDate, ComparisonOperator.Lt)]
    [InlineData("dueDate le 2026-12-05", FilterField.DueDate, ComparisonOperator.Le)]
    [InlineData("dueDate gt 2026-12-05", FilterField.DueDate, ComparisonOperator.Gt)]
    [InlineData("dueDate ge 2026-12-05", FilterField.DueDate, ComparisonOperator.Ge)]
    [InlineData("dueDate eq 2026-12-05", FilterField.DueDate, ComparisonOperator.Eq)]
    [InlineData("createdAt ge 2026-12-01T00:00:00Z", FilterField.CreatedAt, ComparisonOperator.Ge)]
    [InlineData("updatedAt lt 2026-12-01T10:30:00.123Z", FilterField.UpdatedAt, ComparisonOperator.Lt)]
    public void Single_comparison_is_parsed(string filter, FilterField field, ComparisonOperator op)
    {
        var node = Parse(filter).ShouldBeOfType<ComparisonNode>();

        node.Field.ShouldBe(field);
        node.Operator.ShouldBe(op);
    }

    [Fact]
    public void Literals_are_typed()
    {
        ((ComparisonNode)Parse("status eq 'inProgress'")).Value.ShouldBe(TaskItemStatus.InProgress);
        ((ComparisonNode)Parse("dueDate eq 2026-12-24")).Value.ShouldBe(new DateOnly(2026, 12, 24));
        ((ComparisonNode)Parse("createdAt eq 2026-12-01T08:00:00Z")).Value
            .ShouldBe(new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public void And_binds_tighter_than_or()
    {
        var node = Parse("status eq 'notStarted' or status eq 'inProgress' and dueDate lt 2026-12-05");

        var or = node.ShouldBeOfType<OrNode>();
        or.Left.ShouldBeOfType<ComparisonNode>();
        or.Right.ShouldBeOfType<AndNode>();
    }

    [Fact]
    public void Parentheses_override_precedence()
    {
        var node = Parse("(status eq 'notStarted' or status eq 'inProgress') and dueDate le 2026-12-31");

        var and = node.ShouldBeOfType<AndNode>();
        and.Left.ShouldBeOfType<OrNode>();
    }

    [Fact]
    public void Not_binds_tighter_than_and()
    {
        var node = Parse("not status eq 'completed' and dueDate lt 2026-12-05");

        node.ShouldBeOfType<AndNode>().Left.ShouldBeOfType<NotNode>();
    }

    [Fact]
    public void Operators_of_equal_precedence_associate_left()
    {
        var node = Parse("dueDate gt 2026-01-01 and dueDate lt 2026-12-31 and status eq 'completed'");

        var outer = node.ShouldBeOfType<AndNode>();
        outer.Left.ShouldBeOfType<AndNode>();
        outer.Right.ShouldBeOfType<ComparisonNode>().Field.ShouldBe(FilterField.Status);
    }

    [Fact]
    public void Whitespace_around_tokens_is_ignored() =>
        Parse("  ( status  eq 'completed' )  ").ShouldBeOfType<ComparisonNode>();

    [Theory]
    [InlineData("Status eq 'completed'")]
    [InlineData("status EQ 'completed'")]
    [InlineData("status eq 'completed' AND dueDate lt 2026-12-05")]
    public void Field_names_and_operators_are_case_sensitive(string filter) => Reject(filter);

    [Theory]
    [InlineData("title eq 'x'", "title")]
    [InlineData("ownerId eq 'x'", "ownerId")]
    public void Unknown_field_is_rejected(string filter, string field) => Reject(filter).ShouldContain(field);

    [Theory]
    [InlineData("status gt 'completed'")]
    [InlineData("status le 'notStarted'")]
    public void Status_supports_only_eq_and_ne(string filter) => Reject(filter).ShouldContain("status");

    [Theory]
    [InlineData("contains(title, 'x')")]
    [InlineData("status in ('a')")]
    [InlineData("dueDate has 2026-01-01")]
    public void Unsupported_operators_and_functions_are_rejected(string filter) => Reject(filter);

    [Theory]
    [InlineData("status eq 'done'")]
    [InlineData("status eq 2026-12-05")]
    [InlineData("dueDate eq '2026-12-05'")]
    [InlineData("dueDate eq 2026-13-45")]
    [InlineData("dueDate eq 2026-12-05T00:00:00Z")]
    [InlineData("createdAt eq 2026-12-05")]
    [InlineData("createdAt eq 2026-12-05T00:00:00+02:00")]
    public void Literal_must_match_the_field_type(string filter) => Reject(filter);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("status eq")]
    [InlineData("eq 'completed'")]
    [InlineData("(status eq 'completed'")]
    [InlineData("status eq 'completed')")]
    [InlineData("status eq 'completed' and")]
    [InlineData("status eq 'completed' dueDate lt 2026-12-05")]
    [InlineData("status eq 'unterminated")]
    [InlineData("not")]
    [InlineData("()")]
    public void Malformed_expressions_are_rejected(string filter) => Reject(filter);

    [Fact]
    public void Doubled_quote_escapes_a_quote()
    {
        // Unknown status is rejected, but the message proves the literal was read as "it's".
        Reject("status eq 'it''s'").ShouldContain("it's");
    }

    [Fact]
    public void Filters_longer_than_1024_characters_are_rejected() =>
        Reject("status eq 'completed'" + new string(' ', 1010)).ShouldContain("1024");

    [Fact]
    public void Ten_comparisons_are_allowed_but_eleven_are_rejected()
    {
        var ten = string.Join(" or ", Enumerable.Repeat("status eq 'completed'", 10));
        Parse(ten).ShouldBeOfType<OrNode>();

        Reject(ten + " or status eq 'completed'").ShouldContain("10");
    }

    [Fact]
    public void Error_message_points_at_the_problem() =>
        Reject("status eq 'completed' xor dueDate lt 2026-12-05").ShouldContain("xor");
}
