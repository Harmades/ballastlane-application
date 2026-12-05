using System.Net;
using static Tasked.Api.Tests.Infrastructure.Api;

namespace Tasked.Api.Tests.Tasks;

[Collection(ApiGroup.Name)]
public sealed class TaskListTests(ApiFactory factory)
{
    [Fact]
    public async Task List_returns_only_the_callers_tasks_sorted_by_due_date()
    {
        var (client, _) = await factory.NewUserAsync();
        var (other, _) = await factory.NewUserAsync();
        await client.CreateTaskAsync("Later", dueInDays: 9);
        await client.CreateTaskAsync("Sooner", dueInDays: 1);
        await other.CreateTaskAsync("Not mine");

        var response = await client.GetAsync(V("/tasks"));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.BodyAsync();
        body["value"]!.AsArray().Select(t => t!["title"]!.GetValue<string>()).ShouldBe(["Sooner", "Later"]);
        body.ContainsKey("nextLink").ShouldBeFalse();
    }

    [Fact]
    public async Task List_pages_with_an_absolute_nextLink()
    {
        var (client, _) = await factory.NewUserAsync();
        for (var i = 0; i < 3; i++)
        {
            await client.CreateTaskAsync($"T{i}", dueInDays: i);
        }

        var first = await (await client.GetAsync(V("/tasks?maxpagesize=2&orderby=dueDate desc"))).BodyAsync();
        first["value"]!.AsArray().Count.ShouldBe(2);
        var next = new Uri(first["nextLink"]!.GetValue<string>());
        next.IsAbsoluteUri.ShouldBeTrue();
        next.Query.ShouldContain("api-version=" + ApiVersion);

        var second = await (await client.GetAsync(next.PathAndQuery)).BodyAsync();
        second["value"]!.AsArray().Select(t => t!["title"]!.GetValue<string>()).ShouldBe(["T0"]);
        second.ContainsKey("nextLink").ShouldBeFalse();
    }

    [Fact]
    public async Task List_applies_the_filter()
    {
        var (client, _) = await factory.NewUserAsync();
        await client.CreateTaskAsync("Open", status: "inProgress");
        await client.CreateTaskAsync("Done", status: "completed");

        var body = await (await client.GetAsync(V("/tasks?filter=" + Uri.EscapeDataString("status ne 'completed'")))).BodyAsync();

        body["value"]!.AsArray().Select(t => t!["title"]!.GetValue<string>()).ShouldBe(["Open"]);
    }

    [Theory]
    [InlineData("filter=title eq 'x'")]
    [InlineData("filter=status eq")]
    [InlineData("orderby=status asc")]
    [InlineData("maxpagesize=0")]
    [InlineData("maxpagesize=101")]
    [InlineData("skip=-1")]
    [InlineData("skip=abc")]
    [InlineData("top=5")]
    public async Task Invalid_query_parameter_is_rejected(string query)
    {
        var (client, _) = await factory.NewUserAsync();

        var response = await client.GetAsync(V("/tasks?" + query.Replace(" ", "%20", StringComparison.Ordinal)));

        await response.ShouldBeProblemAsync(400, "InvalidQueryParameter");
    }
}
