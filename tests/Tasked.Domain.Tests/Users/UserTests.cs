using Tasked.Domain.Common;
using Tasked.Domain.Users;

namespace Tasked.Domain.Tests.Users;

public sealed class UserTests
{
    private static Result<UserRegistration> Validate(string? email = "Maya@Example.com", string? displayName = "Maya Lopez", string? password = "Sunrise2026") =>
        UserRegistration.Validate(email, displayName, password);

    private static void ShouldFailOn(Result<UserRegistration> result, string field)
    {
        result.IsSuccess.ShouldBeFalse();
        result.Error!.Code.ShouldBe(ErrorCodes.ValidationFailed);
        result.Error.FieldErrors.ShouldContainKey(field);
    }

    [Fact]
    public void Valid_registration_is_accepted_and_normalised()
    {
        var registration = Validate(email: "  Maya@Example.com ", displayName: "  Maya Lopez ").Value;

        registration.Email.Value.ShouldBe("Maya@Example.com");
        registration.Email.Normalized.ShouldBe("maya@example.com");
        registration.DisplayName.ShouldBe("Maya Lopez");
        registration.Password.ShouldBe("Sunrise2026");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-an-email")]
    [InlineData("a@b@c.com")]
    [InlineData("Maya <maya@example.com>")]
    [InlineData("@example.com")]
    public void BR_U_01_Email_must_be_valid(string? email) => ShouldFailOn(Validate(email: email), "email");

    [Fact]
    public void BR_U_01_Email_longer_than_254_characters_is_rejected() =>
        ShouldFailOn(Validate(email: new string('a', 245) + "@example.com"), "email");

    [Fact]
    public void BR_U_02_Emails_differing_only_in_case_normalise_to_the_same_value() =>
        Email.Create("MAYA@example.COM").Value.Normalized.ShouldBe(Email.Create("maya@EXAMPLE.com").Value.Normalized);

    [Theory]
    [InlineData(null)]
    [InlineData("short1")]
    [InlineData("onlyletters")]
    [InlineData("1234567890")]
    public void BR_U_03_Password_policy_is_enforced(string? password) => ShouldFailOn(Validate(password: password), "password");

    [Fact]
    public void BR_U_03_Password_longer_than_128_characters_is_rejected() =>
        ShouldFailOn(Validate(password: new string('a', 128) + "1"), "password");

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void BR_U_04_Display_name_is_required(string? name) => ShouldFailOn(Validate(displayName: name), "displayName");

    [Fact]
    public void BR_U_04_Display_name_longer_than_100_is_rejected() =>
        ShouldFailOn(Validate(displayName: new string('n', 101)), "displayName");

    [Fact]
    public void BR_T_14_All_registration_failures_are_reported_together() =>
        Validate(email: "x", displayName: "", password: "x").Error!.FieldErrors.Keys
            .ShouldBe(["email", "displayName", "password"], ignoreOrder: true);

    [Fact]
    public void Created_user_keeps_the_hash_never_the_password()
    {
        var registration = Validate().Value;
        var now = DateTimeOffset.UtcNow;

        var user = User.Create(Guid.CreateVersion7(), registration, "HASH", now);

        user.PasswordHash.ShouldBe("HASH");
        user.Email.Normalized.ShouldBe("maya@example.com");
        user.CreatedAt.ShouldBe(now);
    }
}
