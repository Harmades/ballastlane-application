using System.Net;
using static Tasked.Api.Tests.Infrastructure.Api;

namespace Tasked.Api.Tests.Identity;

/// <summary>An API host whose sign-in limit is the production default.</summary>
public sealed class RateLimitedApiFactory : ApiFactory
{
    protected override int TokenPermitLimit => 5;
}

public sealed class RateLimitTests(RateLimitedApiFactory factory) : IClassFixture<RateLimitedApiFactory>
{
    [Fact]
    public async Task TR_49_Sixth_attempt_within_a_minute_for_the_same_username_returns_429()
    {
        var client = factory.CreateContractClient();
        var username = $"rl-{Guid.NewGuid():N}@tasked.test";
        for (var i = 0; i < 5; i++)
        {
            (await client.SendAsync(TokenRequest(username, "Wrong1234"))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }

        var limited = await client.SendAsync(TokenRequest(username, "Wrong1234"));

        await limited.ShouldBeProblemAsync(429, "TooManyRequests");
        int.Parse(limited.Header("Retry-After")!, System.Globalization.CultureInfo.InvariantCulture).ShouldBeGreaterThan(0);

        // A different username from the same client has its own budget.
        (await client.SendAsync(TokenRequest($"other-{username}", "Wrong1234"))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
