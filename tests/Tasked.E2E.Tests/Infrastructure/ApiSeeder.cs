using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace Tasked.E2E.Tests.Infrastructure;

public sealed record Account(string Email, string DisplayName, string Password);

public sealed record SeededTask(string Id, string Title, string Status, DateOnly DueDate);

/// <summary>The seeded accounts (TR-83). Tests only read their data (testing § 2.2).</summary>
public static class Seed
{
    public static readonly Account Demo = new("demo@tasked.local", "Demo User", "Demo1234!");
    public static readonly Account Alex = new("alex@tasked.local", "Alex", "Alex1234!");
}

/// <summary>Today in the machine's zone, the same zone the browser uses (TR-F14). Test dates are relative to it.</summary>
public static class Dates
{
    public static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

    public static string Iso(DateOnly date) => date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
}

/// <summary>testing § 2.2: tests that change data create their own user, and tasks, through the public API.</summary>
public sealed class ApiSeeder(Uri apiUrl) : IDisposable
{
    private const string Version = "api-version=2026-12-01";

    private readonly HttpClient _http = CreateClient(apiUrl);

    public static Account NewAccount() => new($"e2e-{Guid.NewGuid():N}@tasked.local", "E2E User", "E2e-pass-1234");

    public async Task<Account> RegisterAsync(Account? account = null)
    {
        account ??= NewAccount();
        using var response = await _http.PostAsJsonAsync(
            new Uri($"/users?{Version}", UriKind.Relative),
            new { email = account.Email, displayName = account.DisplayName, password = account.Password });
        response.EnsureSuccessStatusCode();
        return account;
    }

    public async Task<string> TokenAsync(Account account)
    {
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["username"] = account.Email,
            ["password"] = account.Password,
        });
        using var response = await _http.PostAsync(new Uri($"/auth/token?{Version}", UriKind.Relative), form);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonObject>();
        return body!["access_token"]!.GetValue<string>();
    }

    public async Task<SeededTask> CreateTaskAsync(Account owner, string title, DateOnly dueDate, string status = "notStarted")
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri($"/tasks?{Version}", UriKind.Relative))
        {
            Content = JsonContent.Create(new { title, dueDate = Dates.Iso(dueDate), status }),
        };
        await AuthorizeAsync(request, owner);
        using var response = await _http.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return Read((await response.Content.ReadFromJsonAsync<JsonObject>())!);
    }

    public async Task<IReadOnlyList<SeededTask>> ListTasksAsync(Account owner)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri($"/tasks?{Version}&orderby=dueDate%20asc", UriKind.Relative));
        await AuthorizeAsync(request, owner);
        using var response = await _http.SendAsync(request);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonObject>();
        return [.. body!["value"]!.AsArray().Select(node => Read(node!.AsObject()))];
    }

    private async Task AuthorizeAsync(HttpRequestMessage request, Account account) =>
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await TokenAsync(account));

    private static SeededTask Read(JsonObject task) => new(
        task["id"]!.GetValue<string>(),
        task["title"]!.GetValue<string>(),
        task["status"]!.GetValue<string>(),
        DateOnly.Parse(task["dueDate"]!.GetValue<string>(), System.Globalization.CultureInfo.InvariantCulture));

    private static HttpClient CreateClient(Uri baseAddress)
    {
        var client = new HttpClient { BaseAddress = baseAddress };
        // BR-T-07: "today" is checked in the caller's zone; send the machine's zone, like the browser does.
        var local = TimeZoneInfo.Local;
        var zone = local.HasIanaId ? local.Id
            : TimeZoneInfo.TryConvertWindowsIdToIanaId(local.Id, out var iana) ? iana
            : "UTC";
        client.DefaultRequestHeaders.Add("x-timezone", zone);

        return client;
    }

    public void Dispose() => _http.Dispose();
}
