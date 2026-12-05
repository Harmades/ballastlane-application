using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Tasked.Application.Abstractions;
using Tasked.Application.Users;
using Tasked.Domain.Common;
using Tasked.Domain.Users;

namespace Tasked.Application.Tests.Users;

public sealed class UserServiceTests
{
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IPasswordHasher _hasher = Substitute.For<IPasswordHasher>();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 5, 12, 0, 0, TimeSpan.Zero));
    private readonly UserService _service;

    public UserServiceTests()
    {
        _hasher.Hash(Arg.Any<string>()).Returns(c => "hash:" + c.Arg<string>());
        _users.AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>()).Returns(true);
        _service = new UserService(_users, _hasher, _time);
    }

    [Fact]
    public async Task Register_hashes_the_password_and_stores_the_user()
    {
        var result = await _service.RegisterAsync("Maya@Example.com", "Maya", "Sunrise2026", TestContext.Current.CancellationToken);

        result.Value.PasswordHash.ShouldBe("hash:Sunrise2026");
        result.Value.Email.Normalized.ShouldBe("maya@example.com");
        result.Value.CreatedAt.ShouldBe(_time.GetUtcNow());
        await _users.Received(1).AddAsync(result.Value, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Register_with_invalid_input_stores_nothing()
    {
        var result = await _service.RegisterAsync("bad", "", "x", TestContext.Current.CancellationToken);

        result.Error!.Code.ShouldBe(ErrorCodes.ValidationFailed);
        await _users.DidNotReceiveWithAnyArgs().AddAsync(default!, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task BR_U_02_Register_with_a_taken_email_is_a_conflict()
    {
        _users.AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>()).Returns(false);

        var result = await _service.RegisterAsync("demo@tasked.local", "Demo", "Demo1234!", TestContext.Current.CancellationToken);

        result.Error!.Code.ShouldBe(ErrorCodes.EmailAlreadyRegistered);
        result.Error.Kind.ShouldBe(ErrorKind.Conflict);
    }

    [Fact]
    public async Task Get_returns_the_user()
    {
        var user = User.Create(Guid.CreateVersion7(), UserRegistration.Validate("a@b.c", "A", "abcdefg1").Value, "h", _time.GetUtcNow());
        _users.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);

        (await _service.GetAsync(user.Id, TestContext.Current.CancellationToken)).Value.ShouldBeSameAs(user);
    }

    [Fact]
    public async Task Get_of_a_deleted_user_is_unauthenticated() =>
        (await _service.GetAsync(Guid.CreateVersion7(), TestContext.Current.CancellationToken)).Error!.Code.ShouldBe(ErrorCodes.Unauthenticated);
}
