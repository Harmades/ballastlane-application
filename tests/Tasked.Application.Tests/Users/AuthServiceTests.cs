using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Tasked.Application.Abstractions;
using Tasked.Application.Users;
using Tasked.Domain.Common;
using Tasked.Domain.Users;

namespace Tasked.Application.Tests.Users;

public sealed class AuthServiceTests
{
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IPasswordHasher _hasher = Substitute.For<IPasswordHasher>();
    private readonly ITokenIssuer _tokens = Substitute.For<ITokenIssuer>();
    private readonly AuthService _service;
    private readonly User _demo;

    public AuthServiceTests()
    {
        var registration = UserRegistration.Validate("demo@tasked.local", "Demo User", "Demo1234!").Value;
        _demo = User.Create(Guid.CreateVersion7(), registration, "stored-hash", new FakeTimeProvider().GetUtcNow());
        _users.GetByNormalizedEmailAsync("demo@tasked.local", Arg.Any<CancellationToken>()).Returns(_demo);
        _hasher.Hash(Arg.Any<string>()).Returns("dummy-hash");
        _tokens.Issue(_demo).Returns(new AccessToken("jwt", 3600));
        _service = new AuthService(_users, _hasher, _tokens);
    }

    [Fact]
    public async Task BR_U_06_Correct_credentials_issue_a_token()
    {
        _hasher.Verify("stored-hash", "Demo1234!").Returns(PasswordVerification.Success);

        var result = await _service.SignInAsync("  DEMO@tasked.local ", "Demo1234!", TestContext.Current.CancellationToken);

        result.Value.ShouldBe(new AccessToken("jwt", 3600));
    }

    [Fact]
    public async Task BR_U_07_Wrong_password_is_rejected_generically()
    {
        _hasher.Verify("stored-hash", "wrong").Returns(PasswordVerification.Failed);

        var result = await _service.SignInAsync("demo@tasked.local", "wrong", TestContext.Current.CancellationToken);

        result.Error!.Code.ShouldBe(AuthService.InvalidGrant);
        result.Error.Message.ShouldBe("Invalid email or password.");
    }

    [Fact]
    public async Task BR_U_07_Unknown_email_gets_the_same_error_and_still_verifies_a_hash()
    {
        var result = await _service.SignInAsync("nobody@tasked.local", "Demo1234!", TestContext.Current.CancellationToken);

        result.Error!.Code.ShouldBe(AuthService.InvalidGrant);
        result.Error.Message.ShouldBe("Invalid email or password.");
        _hasher.Received(1).Verify("dummy-hash", "Demo1234!");
    }

    [Fact]
    public async Task BR_U_08_Hash_is_upgraded_when_rehash_is_needed()
    {
        _hasher.Verify("stored-hash", "Demo1234!").Returns(PasswordVerification.SuccessRehashNeeded);
        _hasher.Hash("Demo1234!").Returns("new-hash");

        var result = await _service.SignInAsync("demo@tasked.local", "Demo1234!", TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        _demo.PasswordHash.ShouldBe("new-hash");
        await _users.Received(1).UpdatePasswordHashAsync(_demo, Arg.Any<CancellationToken>());
    }
}
