using Tasked.Application.Abstractions;
using Tasked.Infrastructure.Security;

namespace Tasked.Infrastructure.Tests.Security;

public sealed class PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher _hasher = new();

    [Fact]
    public void BR_U_05_Hash_is_not_the_password_and_verifies()
    {
        var hash = _hasher.Hash("Sunrise2026");

        hash.ShouldNotContain("Sunrise2026");
        _hasher.Verify(hash, "Sunrise2026").ShouldBe(PasswordVerification.Success);
    }

    [Fact]
    public void Wrong_password_fails() => _hasher.Verify(_hasher.Hash("Sunrise2026"), "sunrise2026").ShouldBe(PasswordVerification.Failed);

    [Fact]
    public void Same_password_hashes_differently_each_time() => _hasher.Hash("x1x1x1x1").ShouldNotBe(_hasher.Hash("x1x1x1x1"));

    [Fact]
    public void Malformed_hash_fails_instead_of_throwing() => _hasher.Verify("not-a-hash", "x").ShouldBe(PasswordVerification.Failed);
}
