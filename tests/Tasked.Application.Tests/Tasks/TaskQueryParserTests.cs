using Tasked.Application.Tasks;
using Tasked.Domain.Common;
using SortDirection = Tasked.Application.Tasks.SortDirection;

namespace Tasked.Application.Tests.Tasks;

public sealed class TaskQueryParserTests
{
    [Fact]
    public void Defaults_are_dueDate_ascending_skip_0_page_20()
    {
        var query = TaskQueryParser.Parse(null, null, null, null).Value;

        query.Filter.ShouldBeNull();
        query.Sort.ShouldBe(new TaskSort(TaskSortField.DueDate, SortDirection.Ascending));
        query.Skip.ShouldBe(0);
        query.MaxPageSize.ShouldBe(20);
    }

    [Theory]
    [InlineData("dueDate asc", TaskSortField.DueDate, SortDirection.Ascending)]
    [InlineData("dueDate desc", TaskSortField.DueDate, SortDirection.Descending)]
    [InlineData("createdAt asc", TaskSortField.CreatedAt, SortDirection.Ascending)]
    [InlineData("createdAt desc", TaskSortField.CreatedAt, SortDirection.Descending)]
    [InlineData("title asc", TaskSortField.Title, SortDirection.Ascending)]
    [InlineData("title desc", TaskSortField.Title, SortDirection.Descending)]
    public void Allowed_orderby_values_are_parsed(string orderby, TaskSortField field, SortDirection direction) =>
        TaskQueryParser.Parse(null, orderby, null, null).Value.Sort.ShouldBe(new TaskSort(field, direction));

    [Theory]
    [InlineData("priority asc")]
    [InlineData("dueDate")]
    [InlineData("DueDate asc")]
    [InlineData("dueDate up")]
    public void Unknown_orderby_is_rejected(string orderby) => ShouldReject(null, orderby, null, null);

    [Theory]
    [InlineData(-1)]
    public void Negative_skip_is_rejected(int skip) => ShouldReject(null, null, skip, null);

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void Page_size_outside_1_to_100_is_rejected(int size) => ShouldReject(null, null, null, size);

    [Fact]
    public void Invalid_filter_is_rejected() => ShouldReject("bogus", null, null, null);

    [Fact]
    public void Valid_filter_is_attached() =>
        TaskQueryParser.Parse("status eq 'completed'", null, 40, 10).Value.ShouldSatisfyAllConditions(
            q => q.Filter.ShouldNotBeNull(),
            q => q.Skip.ShouldBe(40),
            q => q.MaxPageSize.ShouldBe(10));

    private static void ShouldReject(string? filter, string? orderby, int? skip, int? size)
    {
        var result = TaskQueryParser.Parse(filter, orderby, skip, size);
        result.IsSuccess.ShouldBeFalse();
        result.Error!.Code.ShouldBe(ErrorCodes.InvalidQueryParameter);
    }
}
