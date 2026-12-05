using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Tasked.Api.Tests.Infrastructure;

/// <summary>Request helpers shared by the API tests.</summary>
internal static class Api
{
    public const string ApiVersion = "2026-12-01";

    public static string V(string path) => path + (path.Contains('?', StringComparison.Ordinal) ? "&" : "?") + "api-version=" + ApiVersion;

    public static HttpRequestMessage Json(HttpMethod method, string url, object body, string mediaType = "application/json") => new(method, url)
    {
        Content = new StringContent(body as string ?? JsonSerializer.Serialize(body), Encoding.UTF8, mediaType),
    };

    public static HttpRequestMessage Patch(string url, object body) => Json(HttpMethod.Patch, url, body, "application/merge-patch+json");

    /// <summary>Parses the (buffered) body; safe to call more than once.</summary>
    public static async Task<JsonObject> BodyAsync(this HttpResponseMessage response) =>
        JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!.AsObject();

    public static string? Header(this HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) || response.Content.Headers.TryGetValues(name, out values)
            ? string.Join(",", values)
            : null;

    public static string Today(int offsetDays = 0) =>
        DateOnly.FromDateTime(DateTime.UtcNow).AddDays(offsetDays).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Registers a fresh user and returns a client signed in as that user.</summary>
    public static async Task<(ContractClient Client, string Email)> NewUserAsync(this ApiFactory factory)
    {
        var anonymous = factory.CreateContractClient();
        var email = $"user-{Guid.NewGuid():N}@tasked.test";
        var register = await anonymous.SendAsync(Json(HttpMethod.Post, V("/users"), new { email, displayName = "Test User", password = "Password123" }));
        register.EnsureSuccessStatusCode();
        var token = await TokenAsync(anonymous, email, "Password123");
        return (factory.CreateContractClient(token), email);
    }

    public static async Task<string> TokenAsync(ContractClient client, string email, string password)
    {
        var response = await client.SendAsync(TokenRequest(email, password));
        response.EnsureSuccessStatusCode();
        return (await response.BodyAsync())["access_token"]!.GetValue<string>();
    }

    public static HttpRequestMessage TokenRequest(string username, string password, string grantType = "password") =>
        new(HttpMethod.Post, V("/auth/token"))
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = grantType,
                ["username"] = username,
                ["password"] = password,
            }),
        };

    public static async Task<JsonObject> CreateTaskAsync(this ContractClient client, string title = "Task", int dueInDays = 7, string? status = null)
    {
        var response = await client.SendAsync(Json(HttpMethod.Post, V("/tasks"), new { title, dueDate = Today(dueInDays), status = status ?? "notStarted" }));
        response.EnsureSuccessStatusCode();
        return await response.BodyAsync();
    }

    public static void ShouldBeProblem(this HttpResponseMessage response, int status, string code)
    {
        ((int)response.StatusCode).ShouldBe(status);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        response.Header("x-error-code").ShouldBe(code);
    }

    public static async Task ShouldBeProblemAsync(this HttpResponseMessage response, int status, string code)
    {
        response.ShouldBeProblem(status, code);
        var body = await response.BodyAsync();
        body["code"]!.GetValue<string>().ShouldBe(code);
        body["status"]!.GetValue<int>().ShouldBe(status);
        body["traceId"]!.GetValue<string>().ShouldMatch("^[0-9a-f]{32}$");
    }

    public static MediaTypeHeaderValue MediaType(string value) => new(value);
}
