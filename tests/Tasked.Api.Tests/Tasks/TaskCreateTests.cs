using System.Net;
using static Tasked.Api.Tests.Infrastructure.Api;

namespace Tasked.Api.Tests.Tasks;

[Collection(ApiGroup.Name)]
public sealed class TaskCreateTests(ApiFactory factory)
{
    [Fact]
    public async Task Create_returns_201_with_absolute_location_etag_and_the_task()
    {
        var (client, _) = await factory.NewUserAsync();

        var response = await client.SendAsync(Json(HttpMethod.Post, V("/tasks"), new { title = "  Buy milk  ", dueDate = Today() }));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var body = await response.BodyAsync();
        var id = body["id"]!.GetValue<string>();
        body["title"]!.GetValue<string>().ShouldBe("Buy milk"); // BR-T-02
        body["status"]!.GetValue<string>().ShouldBe("notStarted"); // BR-T-05
        body["etag"]!.GetValue<string>().ShouldBe("\"1\"");
        response.Headers.ETag!.Tag.ShouldBe("\"1\"");
        response.Headers.Location!.IsAbsoluteUri.ShouldBeTrue();
        response.Headers.Location.AbsolutePath.ShouldBe($"/tasks/{id}");
        response.Headers.Location.Query.ShouldContain("api-version=" + ApiVersion);
    }

    [Fact]
    public async Task Create_sets_the_owner_to_the_caller()
    {
        var (client, _) = await factory.NewUserAsync();
        var me = await (await client.GetAsync(V("/users/me"))).BodyAsync();

        var task = await client.CreateTaskAsync();

        task["ownerId"]!.GetValue<string>().ShouldBe(me["id"]!.GetValue<string>());
    }

    [Fact]
    public async Task BR_T_14_All_validation_failures_are_reported_together()
    {
        var (client, _) = await factory.NewUserAsync();

        var response = await client.SendAsync(Json(HttpMethod.Post, V("/tasks"), new { title = "   ", dueDate = Today(-1), status = "done" }));

        await response.ShouldBeProblemAsync(400, "ValidationFailed");
        var errors = (await response.BodyAsync())["errors"]!.AsObject();
        errors.Select(e => e.Key).ShouldBe(["dueDate", "status", "title"], ignoreOrder: true);
    }

    [Fact]
    public async Task BR_T_03_Title_longer_than_200_is_rejected()
    {
        var (client, _) = await factory.NewUserAsync();

        var response = await client.SendAsync(Json(HttpMethod.Post, V("/tasks"), new { title = new string('a', 201), dueDate = Today() }));

        await response.ShouldBeProblemAsync(400, "ValidationFailed");
    }

    [Fact]
    public async Task BR_T_07_Today_is_evaluated_in_the_callers_time_zone()
    {
        var (client, _) = await factory.NewUserAsync();
        // Kiritimati (UTC+14) is always at least one calendar day ahead of UTC-12.
        var westToday = TodayIn("Etc/GMT+12");

        var east = Json(HttpMethod.Post, V("/tasks"), new { title = "East", dueDate = westToday });
        east.Headers.Add("x-timezone", "Pacific/Kiritimati");
        var west = Json(HttpMethod.Post, V("/tasks"), new { title = "West", dueDate = westToday });
        west.Headers.Add("x-timezone", "Etc/GMT+12");

        await (await client.SendAsync(east)).ShouldBeProblemAsync(400, "ValidationFailed");
        (await client.SendAsync(west)).StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task BR_T_15_Unknown_time_zone_is_rejected()
    {
        var (client, _) = await factory.NewUserAsync();
        var request = Json(HttpMethod.Post, V("/tasks"), new { title = "T", dueDate = Today(1) });
        request.Headers.Add("x-timezone", "Mars/Olympus_Mons");

        await (await client.SendAsync(request)).ShouldBeProblemAsync(400, "InvalidTimeZone");
    }

    [Fact]
    public async Task Unknown_field_is_rejected()
    {
        var (client, _) = await factory.NewUserAsync();

        var response = await client.SendAsync(Json(HttpMethod.Post, V("/tasks"), new { title = "T", dueDate = Today(), colour = "red" }));

        await response.ShouldBeProblemAsync(400, "UnknownField");
    }

    [Fact]
    public async Task BR_T_12_Read_only_field_on_create_is_rejected()
    {
        var (client, _) = await factory.NewUserAsync();

        var response = await client.SendAsync(Json(HttpMethod.Post, V("/tasks"), new { id = Guid.NewGuid(), title = "T", dueDate = Today() }));

        await response.ShouldBeProblemAsync(400, "ReadOnlyField");
    }

    [Theory]
    [InlineData("{not json", "InvalidRequestBody")]
    [InlineData("[1,2]", "InvalidRequestBody")]
    [InlineData("{\"title\": 5, \"dueDate\": \"2099-01-01\"}", "InvalidRequestBody")]
    [InlineData("{\"title\": \"T\", \"dueDate\": \"01/02/2099\"}", "ValidationFailed")]
    [InlineData("{\"title\": \"T\"}", "ValidationFailed")]
    public async Task Malformed_body_is_rejected(string body, string code)
    {
        var (client, _) = await factory.NewUserAsync();

        var response = await client.SendAsync(Json(HttpMethod.Post, V("/tasks"), body));

        await response.ShouldBeProblemAsync(400, code);
    }

    [Fact]
    public async Task Problem_traceId_is_the_trace_id_of_the_incoming_traceparent()
    {
        var (client, _) = await factory.NewUserAsync();
        const string traceId = "4bf92f3577b34da6a3ce929d0e0e4736";
        var request = Json(HttpMethod.Post, V("/tasks"), new { title = "" , dueDate = Today() });
        request.Headers.Add("traceparent", $"00-{traceId}-00f067aa0ba902b7-01");

        var response = await client.SendAsync(request);

        (await response.BodyAsync())["traceId"]!.GetValue<string>().ShouldBe(traceId);
    }

    internal static string TodayIn(string zone) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, TimeZoneInfo.FindSystemTimeZoneById(zone)).DateTime)
            .ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
}
