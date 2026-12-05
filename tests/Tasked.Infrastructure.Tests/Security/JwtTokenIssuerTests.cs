using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Tasked.Domain.Users;
using Tasked.Infrastructure.Security;

namespace Tasked.Infrastructure.Tests.Security;

public sealed class JwtTokenIssuerTests
{
    private static readonly JwtOptions Options = new()
    {
        Issuer = "https://tasked.local",
        Audience = "tasked-api",
        SigningKey = "unit-test-signing-key-0123456789abcdef",
        LifetimeMinutes = 60,
    };

    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 5, 10, 0, 0, TimeSpan.Zero));

    [Fact]
    public async Task TR_41_Token_is_HS256_with_the_required_claims_and_a_60_minute_lifetime()
    {
        var user = User.Create(Guid.CreateVersion7(), UserRegistration.Validate("maya@example.com", "Maya", "Sunrise2026").Value, "h", _time.GetUtcNow());
        var issuer = new JwtTokenIssuer(Microsoft.Extensions.Options.Options.Create(Options), _time);

        var token = issuer.Issue(user);

        token.ExpiresInSeconds.ShouldBe(3600);
        var validation = await new JsonWebTokenHandler().ValidateTokenAsync(token.Token, new TokenValidationParameters
        {
            ValidIssuer = Options.Issuer,
            ValidAudience = Options.Audience,
            IssuerSigningKey = Options.CreateSigningKey(),
            ValidateLifetime = false,
        });
        validation.IsValid.ShouldBeTrue(validation.Exception?.Message);
        var jwt = (JsonWebToken)validation.SecurityToken;
        jwt.Alg.ShouldBe(SecurityAlgorithms.HmacSha256);
        jwt.Subject.ShouldBe(user.Id.ToString());
        jwt.GetClaim("email").Value.ShouldBe("maya@example.com");
        jwt.GetClaim("name").Value.ShouldBe("Maya");
        jwt.Id.ShouldNotBeNullOrEmpty();
        jwt.IssuedAt.ShouldBe(_time.GetUtcNow().UtcDateTime);
        jwt.ValidTo.ShouldBe(_time.GetUtcNow().AddMinutes(60).UtcDateTime);
    }

    [Fact]
    public void TR_43_Signing_key_shorter_than_32_characters_is_rejected()
    {
        var weak = new JwtOptions { Issuer = "i", Audience = "a", SigningKey = new string('k', 31) };

        Should.Throw<OptionsValidationException>(() => new JwtOptionsValidator().Validate(null, weak).ThrowIfFailed(weak));
    }

    [Fact]
    public void TR_43_Signing_key_of_32_characters_is_accepted_and_used_as_utf8()
    {
        var key = new string('k', 32);
        var options = new JwtOptions { Issuer = "i", Audience = "a", SigningKey = key };

        new JwtOptionsValidator().Validate(null, options).Succeeded.ShouldBeTrue();
        options.CreateSigningKey().Key.ShouldBe(System.Text.Encoding.UTF8.GetBytes(key));
    }
}

internal static class OptionsValidationExtensions
{
    public static void ThrowIfFailed(this ValidateOptionsResult result, JwtOptions options)
    {
        if (result.Failed)
        {
            throw new OptionsValidationException(nameof(JwtOptions), typeof(JwtOptions), result.Failures);
        }
    }
}
