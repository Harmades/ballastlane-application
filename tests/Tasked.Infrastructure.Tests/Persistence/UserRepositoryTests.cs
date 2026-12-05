using Tasked.Domain.Users;
using Tasked.Infrastructure.Persistence;

namespace Tasked.Infrastructure.Tests.Persistence;

[Collection(PostgresCollection.Name)]
public sealed class UserRepositoryTests(PostgresFixture postgres)
{
    private readonly UserRepository _repository = new(postgres.DataSource);

    public static User NewUser(string? email = null)
    {
        email ??= $"user-{Guid.NewGuid():N}@Tasked.Local";
        var registration = UserRegistration.Validate(email, "Test User", "Password123").Value;
        return User.Create(Guid.CreateVersion7(), registration, "hash", new DateTimeOffset(2026, 12, 5, 10, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task Added_user_can_be_read_by_id_and_by_normalised_email()
    {
        var user = NewUser();
        var ct = TestContext.Current.CancellationToken;

        (await _repository.AddAsync(user, ct)).ShouldBeTrue();

        var byId = await _repository.GetByIdAsync(user.Id, ct);
        byId.ShouldNotBeNull();
        byId.Email.Value.ShouldBe(user.Email.Value);
        byId.DisplayName.ShouldBe("Test User");
        byId.PasswordHash.ShouldBe("hash");
        byId.CreatedAt.ShouldBe(user.CreatedAt);
        (await _repository.GetByNormalizedEmailAsync(user.Email.Normalized, ct))!.Id.ShouldBe(user.Id);
    }

    [Fact]
    public async Task BR_U_02_Duplicate_email_in_any_case_is_refused()
    {
        var email = $"dup-{Guid.NewGuid():N}@tasked.local";
        var ct = TestContext.Current.CancellationToken;
        await _repository.AddAsync(NewUser(email), ct);

        (await _repository.AddAsync(NewUser(email.ToUpperInvariant()), ct)).ShouldBeFalse();
    }

    [Fact]
    public async Task Unknown_user_is_null() =>
        (await _repository.GetByIdAsync(Guid.CreateVersion7(), TestContext.Current.CancellationToken)).ShouldBeNull();

    [Fact]
    public async Task BR_U_08_Password_hash_can_be_upgraded()
    {
        var user = NewUser();
        var ct = TestContext.Current.CancellationToken;
        await _repository.AddAsync(user, ct);

        user.UpgradePasswordHash("new-hash");
        await _repository.UpdatePasswordHashAsync(user, ct);

        (await _repository.GetByIdAsync(user.Id, ct))!.PasswordHash.ShouldBe("new-hash");
    }
}
