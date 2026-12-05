using System.Net;
using System.Net.Http.Headers;
using static Tasked.Api.Tests.Infrastructure.Api;

namespace Tasked.Api.Tests.Tasks;

/// <summary>GET, PATCH and DELETE on /tasks/{taskId}.</summary>
[Collection(ApiGroup.Name)]
public sealed class TaskItemTests(ApiFactory factory)
{
    private static string Url(string id) => V($"/tasks/{id}");

    [Fact]
    public async Task Get_returns_the_task_with_its_etag()
    {
        var (client, _) = await factory.NewUserAsync();
        var task = await client.CreateTaskAsync("Read me");

        var response = await client.GetAsync(Url(task["id"]!.GetValue<string>()));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.ETag!.Tag.ShouldBe("\"1\"");
        (await response.BodyAsync())["title"]!.GetValue<string>().ShouldBe("Read me");
    }

    [Fact]
    public async Task Get_with_matching_If_None_Match_returns_304()
    {
        var (client, _) = await factory.NewUserAsync();
        var task = await client.CreateTaskAsync();
        var request = new HttpRequestMessage(HttpMethod.Get, Url(task["id"]!.GetValue<string>()));
        request.Headers.IfNoneMatch.Add(new EntityTagHeaderValue("\"1\""));

        var response = await client.SendAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.NotModified);
        response.Headers.ETag!.Tag.ShouldBe("\"1\"");
    }

    [Fact]
    public async Task Get_unknown_task_returns_404()
    {
        var (client, _) = await factory.NewUserAsync();

        await (await client.GetAsync(Url(Guid.NewGuid().ToString()))).ShouldBeProblemAsync(404, "TaskNotFound");
    }

    [Fact]
    public async Task Get_with_a_malformed_id_returns_404()
    {
        var (client, _) = await factory.NewUserAsync();

        await (await client.GetAsync(Url("not-a-guid"))).ShouldBeProblemAsync(404, "TaskNotFound");
    }

    [Fact]
    public async Task BR_T_09_Another_users_task_is_not_found_for_read_update_and_delete()
    {
        var (owner, _) = await factory.NewUserAsync();
        var (intruder, _) = await factory.NewUserAsync();
        var id = (await owner.CreateTaskAsync())["id"]!.GetValue<string>();

        await (await intruder.GetAsync(Url(id))).ShouldBeProblemAsync(404, "TaskNotFound");
        await (await intruder.SendAsync(Patch(Url(id), new { title = "Mine now" }))).ShouldBeProblemAsync(404, "TaskNotFound");
        (await intruder.DeleteAsync(Url(id))).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var still = await owner.GetAsync(Url(id));
        still.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await still.BodyAsync())["title"]!.GetValue<string>().ShouldBe("Task");
    }

    [Fact]
    public async Task Patch_applies_a_merge_patch_and_bumps_the_etag()
    {
        var (client, _) = await factory.NewUserAsync();
        var task = await client.CreateTaskAsync();
        var id = task["id"]!.GetValue<string>();
        await client.SendAsync(Patch(Url(id), new { description = "Some notes" }));

        var response = await client.SendAsync(Patch(Url(id), "{\"status\":\"completed\",\"description\":null}"));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.ETag!.Tag.ShouldBe("\"3\"");
        var body = await response.BodyAsync();
        body["status"]!.GetValue<string>().ShouldBe("completed");
        body["title"]!.GetValue<string>().ShouldBe("Task");
        body["description"]?.GetValue<string?>().ShouldBeNull();
        body["etag"]!.GetValue<string>().ShouldBe("\"3\"");
    }

    [Fact]
    public async Task BR_T_10_Stale_If_Match_returns_412()
    {
        var (client, _) = await factory.NewUserAsync();
        var id = (await client.CreateTaskAsync())["id"]!.GetValue<string>();
        var first = Patch(Url(id), new { title = "First" });
        first.Headers.IfMatch.Add(new EntityTagHeaderValue("\"1\""));
        (await client.SendAsync(first)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var second = Patch(Url(id), new { title = "Second" });
        second.Headers.IfMatch.Add(new EntityTagHeaderValue("\"1\""));

        await (await client.SendAsync(second)).ShouldBeProblemAsync(412, "PreconditionFailed");
    }

    [Fact]
    public async Task Patch_with_json_content_type_returns_415()
    {
        var (client, _) = await factory.NewUserAsync();
        var id = (await client.CreateTaskAsync())["id"]!.GetValue<string>();

        var response = await client.SendAsync(Json(HttpMethod.Patch, Url(id), new { title = "x" }));

        await response.ShouldBeProblemAsync(415, "UnsupportedMediaType");
    }

    [Fact]
    public async Task Patch_unknown_task_returns_404()
    {
        var (client, _) = await factory.NewUserAsync();

        await (await client.SendAsync(Patch(Url(Guid.NewGuid().ToString()), new { title = "x" }))).ShouldBeProblemAsync(404, "TaskNotFound");
    }

    [Fact]
    public async Task BR_T_12_Read_only_field_with_a_different_value_is_rejected_but_an_equal_value_is_allowed()
    {
        var (client, _) = await factory.NewUserAsync();
        var task = await client.CreateTaskAsync();
        var id = task["id"]!.GetValue<string>();

        await (await client.SendAsync(Patch(Url(id), new { ownerId = Guid.NewGuid() }))).ShouldBeProblemAsync(400, "ReadOnlyField");
        (await client.SendAsync(Patch(Url(id), new { id, title = "Same id" }))).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData("{\"title\":null}", "ValidationFailed")]
    [InlineData("{\"status\":\"archived\"}", "ValidationFailed")]
    [InlineData("{\"colour\":\"red\"}", "UnknownField")]
    [InlineData("{}", "InvalidRequestBody")]
    [InlineData("{oops", "InvalidRequestBody")]
    public async Task Invalid_patch_is_rejected(string body, string code)
    {
        var (client, _) = await factory.NewUserAsync();
        var id = (await client.CreateTaskAsync())["id"]!.GetValue<string>();

        await (await client.SendAsync(Patch(Url(id), body))).ShouldBeProblemAsync(400, code);
    }

    [Fact]
    public async Task BR_T_08_Changing_the_due_date_to_the_past_is_rejected()
    {
        var (client, _) = await factory.NewUserAsync();
        var id = (await client.CreateTaskAsync())["id"]!.GetValue<string>();

        await (await client.SendAsync(Patch(Url(id), new { dueDate = Today(-2) }))).ShouldBeProblemAsync(400, "ValidationFailed");
    }

    [Fact]
    public async Task BR_T_13_Delete_is_idempotent()
    {
        var (client, _) = await factory.NewUserAsync();
        var id = (await client.CreateTaskAsync())["id"]!.GetValue<string>();

        (await client.DeleteAsync(Url(id))).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await client.DeleteAsync(Url(id))).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        await (await client.GetAsync(Url(id))).ShouldBeProblemAsync(404, "TaskNotFound");
    }
}
