using System.Net;
using Microsoft.IdentityModel.JsonWebTokens;
using static Tasked.Api.Tests.Infrastructure.Api;

namespace Tasked.Api.Tests.Identity;

[Collection(ApiGroup.Name)]
public sealed class IdentityTests(ApiFactory factory)
{
    private static string NewEmail() => $"id-{Guid.NewGuid():N}@tasked.test";

    private static HttpRequestMessage Register(object body) => Json(HttpMethod.Post, V("/users"), body);

    [Fact]
    public async Task Register_returns_201_without_the_password()
    {
        var client = factory.CreateContractClient();
        var email = NewEmail();

        var response = await client.SendAsync(Register(new { email = $"  {email.ToUpperInvariant()} ", displayName = " Maya ", password = "Sunrise2026" }));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        response.Headers.Location!.IsAbsoluteUri.ShouldBeTrue();
        var body = await response.BodyAsync();
        body.ContainsKey("password").ShouldBeFalse();
        body["email"]!.GetValue<string>().ShouldBe(email.ToUpperInvariant());
        body["displayName"]!.GetValue<string>().ShouldBe("Maya");
    }

    [Fact]
    public async Task BR_U_02_Email_is_unique_case_insensitively()
    {
        var client = factory.CreateContractClient();
        var email = NewEmail();
        (await client.SendAsync(Register(new { email, displayName = "A", password = "Password1" }))).StatusCode.ShouldBe(HttpStatusCode.Created);

        var response = await client.SendAsync(Register(new { email = email.ToUpperInvariant(), displayName = "B", password = "Password1" }));

        await response.ShouldBeProblemAsync(409, "EmailAlreadyRegistered");
    }

    [Fact]
    public async Task BR_U_01_03_04_Invalid_registration_reports_every_field()
    {
        var client = factory.CreateContractClient();

        var response = await client.SendAsync(Register(new { email = "not-an-email", displayName = " ", password = "short" }));

        await response.ShouldBeProblemAsync(400, "ValidationFailed");
        (await response.BodyAsync())["errors"]!.AsObject().Select(e => e.Key).ShouldBe(["displayName", "email", "password"], ignoreOrder: true);
    }

    [Theory]
    [InlineData("{\"email\":\"a@b.co\",\"displayName\":\"A\",\"password\":\"Password1\",\"role\":\"admin\"}", "UnknownField")]
    [InlineData("{\"id\":\"0193a6f0-1111-7aaa-8bbb-222233334444\",\"email\":\"a@b.co\",\"displayName\":\"A\",\"password\":\"Password1\"}", "ReadOnlyField")]
    [InlineData("{\"email\":", "InvalidRequestBody")]
    public async Task Malformed_registration_is_rejected(string body, string code)
    {
        var client = factory.CreateContractClient();

        await (await client.SendAsync(Register(body))).ShouldBeProblemAsync(400, code);
    }

    [Fact]
    public async Task TR_40_41_Token_endpoint_issues_a_60_minute_jwt_and_disables_caching()
    {
        var client = factory.CreateContractClient();
        var email = NewEmail();
        await client.SendAsync(Register(new { email, displayName = "Maya", password = "Password1" }));

        var response = await client.SendAsync(TokenRequest(email, "Password1"));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.CacheControl!.NoStore.ShouldBeTrue();
        response.Headers.Pragma.ToString().ShouldBe("no-cache");
        var body = await response.BodyAsync();
        body["token_type"]!.GetValue<string>().ShouldBe("Bearer");
        body["expires_in"]!.GetValue<int>().ShouldBe(3600);
        var jwt = new JsonWebToken(body["access_token"]!.GetValue<string>());
        jwt.Alg.ShouldBe("HS256");
        jwt.GetClaim("email").Value.ShouldBe(email);
        jwt.GetClaim("name").Value.ShouldBe("Maya");
        jwt.Audiences.ShouldBe(["tasked-api"]);
        jwt.Issuer.ShouldBe("tasked");
    }

    [Fact]
    public async Task BR_U_07_Unknown_email_and_wrong_password_get_the_same_response()
    {
        var client = factory.CreateContractClient();
        var email = NewEmail();
        await client.SendAsync(Register(new { email, displayName = "Maya", password = "Password1" }));

        var wrong = await client.SendAsync(TokenRequest(email, "Password2"));
        var unknown = await client.SendAsync(TokenRequest(NewEmail(), "Password1"));

        wrong.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        unknown.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var wrongBody = await wrong.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        wrongBody.ShouldBe(await unknown.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        (await wrong.BodyAsync())["error"]!.GetValue<string>().ShouldBe("invalid_grant");
    }

    [Theory]
    [InlineData("client_credentials", "a@b.co", "x", "unsupported_grant_type")]
    [InlineData("password", "", "x", "invalid_request")]
    [InlineData("password", "a@b.co", "", "invalid_request")]
    public async Task Token_endpoint_returns_oauth_errors(string grantType, string username, string password, string error)
    {
        var client = factory.CreateContractClient();

        var response = await client.SendAsync(TokenRequest(username, password, grantType));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.BodyAsync())["error"]!.GetValue<string>().ShouldBe(error);
    }

    [Fact]
    public async Task Token_endpoint_without_form_fields_is_invalid_request()
    {
        var client = factory.CreateContractClient();
        var request = new HttpRequestMessage(HttpMethod.Post, V("/auth/token")) { Content = new FormUrlEncodedContent([]) };

        var response = await client.SendAsync(request);

        (await response.BodyAsync())["error"]!.GetValue<string>().ShouldBe("invalid_request");
    }

    [Fact]
    public async Task Users_me_returns_the_signed_in_user()
    {
        var (client, email) = await factory.NewUserAsync();

        var response = await client.GetAsync(V("/users/me"));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.BodyAsync())["email"]!.GetValue<string>().ShouldBe(email);
    }
}
