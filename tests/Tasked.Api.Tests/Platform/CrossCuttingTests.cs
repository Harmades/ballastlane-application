using System.Net;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using static Tasked.Api.Tests.Infrastructure.Api;

namespace Tasked.Api.Tests.Platform;

/// <summary>Versioning, authentication, CORS and health, across every operation.</summary>
[Collection(ApiGroup.Name)]
public sealed class CrossCuttingTests(ApiFactory factory)
{
    /// <summary>Every ProblemDetails operation. The token endpoint answers OAuth errors instead (see below).</summary>
    public static TheoryData<string, string> Operations => new()
    {
        { "GET", "/tasks" },
        { "POST", "/tasks" },
        { "GET", "/tasks/{id}" },
        { "PATCH", "/tasks/{id}" },
        { "DELETE", "/tasks/{id}" },
        { "GET", "/users/me" },
        { "POST", "/users" },
    };

    public static TheoryData<string, string> ProtectedOperations => new()
    {
        { "GET", "/tasks" },
        { "POST", "/tasks" },
        { "GET", "/tasks/{id}" },
        { "PATCH", "/tasks/{id}" },
        { "DELETE", "/tasks/{id}" },
        { "GET", "/users/me" },
    };

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task Missing_api_version_is_rejected(string method, string path)
    {
        var (client, _) = await factory.NewUserAsync();

        var response = await client.SendAsync(Request(method, path.Replace("{id}", Guid.NewGuid().ToString(), StringComparison.Ordinal)));

        await response.ShouldBeProblemAsync(400, "MissingApiVersionParameter");
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task Unsupported_api_version_is_rejected(string method, string path)
    {
        var (client, _) = await factory.NewUserAsync();

        var response = await client.SendAsync(Request(method, path.Replace("{id}", Guid.NewGuid().ToString(), StringComparison.Ordinal) + "?api-version=2020-01-01"));

        await response.ShouldBeProblemAsync(400, "UnsupportedApiVersionValue");
    }

    [Theory]
    [InlineData("")]
    [InlineData("?api-version=2020-01-01")]
    public async Task Token_endpoint_reports_a_bad_api_version_as_an_oauth_invalid_request(string query)
    {
        var client = factory.CreateContractClient();

        var response = await client.SendAsync(Request("POST", "/auth/token" + query));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.BodyAsync())["error"]!.GetValue<string>().ShouldBe("invalid_request");
    }

    [Theory]
    [MemberData(nameof(ProtectedOperations))]
    public async Task Missing_token_returns_401_problem_with_challenge(string method, string path)
    {
        var client = factory.CreateContractClient();

        var response = await client.SendAsync(Request(method, V(path.Replace("{id}", Guid.NewGuid().ToString(), StringComparison.Ordinal))));

        await response.ShouldBeProblemAsync(401, "Unauthenticated");
        response.Headers.WwwAuthenticate.ToString().ShouldStartWith("Bearer");
    }

    [Theory]
    [InlineData("expired")]
    [InlineData("wrong-key")]
    [InlineData("wrong-audience")]
    [InlineData("garbage")]
    public async Task Invalid_token_returns_401(string kind)
    {
        var token = kind switch
        {
            "expired" => Token(ApiFactory.SigningKey, "tasked-api", DateTime.UtcNow.AddHours(-2), DateTime.UtcNow.AddHours(-1)),
            "wrong-key" => Token("another-signing-key-that-is-long-enough-0123456789", "tasked-api"),
            "wrong-audience" => Token(ApiFactory.SigningKey, "someone-else"),
            _ => "not.a.jwt",
        };
        var client = factory.CreateContractClient(token);

        await (await client.GetAsync(V("/tasks"))).ShouldBeProblemAsync(401, "Unauthenticated");
    }

    [Fact]
    public async Task Valid_token_for_a_user_that_no_longer_exists_returns_401_on_users_me()
    {
        var client = factory.CreateContractClient(Token(ApiFactory.SigningKey, "tasked-api"));

        await (await client.GetAsync(V("/users/me"))).ShouldBeProblemAsync(401, "Unauthenticated");
    }

    [Fact]
    public async Task Health_endpoints_are_anonymous()
    {
        var client = factory.CreateClient();

        (await client.GetAsync(new Uri("/health", UriKind.Relative), TestContext.Current.CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await client.GetAsync(new Uri("/alive", UriKind.Relative), TestContext.Current.CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task TR_46_CORS_allows_only_the_configured_origin_and_exposes_the_contract_headers()
    {
        var client = factory.CreateClient();

        var allowed = await client.SendAsync(Preflight("https://web.tasked.test"), TestContext.Current.CancellationToken);
        var denied = await client.SendAsync(Preflight("https://evil.test"), TestContext.Current.CancellationToken);

        allowed.Headers.GetValues("Access-Control-Allow-Origin").ShouldBe(["https://web.tasked.test"]);
        denied.Headers.Contains("Access-Control-Allow-Origin").ShouldBeFalse();

        var get = new HttpRequestMessage(HttpMethod.Get, V("/tasks"));
        get.Headers.Add("Origin", "https://web.tasked.test");
        var response = await client.SendAsync(get, TestContext.Current.CancellationToken);
        var exposed = string.Join(",", response.Headers.GetValues("Access-Control-Expose-Headers"));
        foreach (var header in new[] { "ETag", "Location", "x-error-code" })
        {
            exposed.ShouldContain(header, Case.Insensitive);
        }
    }

    [Fact]
    public async Task Unhandled_routes_return_problem_404()
    {
        var (contract, _) = await factory.NewUserAsync();
        var client = contract.Http;

        var response = await client.GetAsync(new Uri(V("/nowhere"), UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
    }

    private static HttpRequestMessage Preflight(string origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, V("/tasks"));
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "PATCH");
        request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type,if-match,x-timezone,traceparent");
        return request;
    }

    private static HttpRequestMessage Request(string method, string url)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (method is "POST" or "PATCH")
        {
            request.Content = url.StartsWith("/auth/token", StringComparison.Ordinal)
                ? new FormUrlEncodedContent(new Dictionary<string, string> { ["grant_type"] = "password", ["username"] = "a@b.c", ["password"] = "x" })
                : new StringContent("{\"title\":\"T\"}", Encoding.UTF8, method == "PATCH" ? "application/merge-patch+json" : "application/json");
        }

        return request;
    }

    private static string Token(string key, string audience, DateTime? notBefore = null, DateTime? expires = null)
    {
        var start = notBefore ?? DateTime.UtcNow.AddMinutes(-1);
        return new JsonWebTokenHandler { SetDefaultTimesOnTokenCreation = false }.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = "tasked",
            Audience = audience,
            IssuedAt = start,
            NotBefore = start,
            Expires = expires ?? DateTime.UtcNow.AddMinutes(30),
            Subject = new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString())]),
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256),
        });
    }
}
