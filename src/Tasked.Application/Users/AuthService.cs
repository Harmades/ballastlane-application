using Tasked.Application.Abstractions;
using Tasked.Domain.Common;

namespace Tasked.Application.Users;

/// <summary>Password sign-in (BR-U-06 to BR-U-08).</summary>
public sealed class AuthService(IUserRepository users, IPasswordHasher hasher, ITokenIssuer tokens)
{
    /// <summary>OAuth 2.0 error code for bad credentials (RFC 6749 § 5.2).</summary>
    public const string InvalidGrant = "invalid_grant";

    private readonly Lazy<string> _dummyHash = new(() => hasher.Hash("timing-equaliser-not-a-password"));

    public async Task<Result<AccessToken>> SignInAsync(string? username, string? password, CancellationToken cancellationToken)
    {
        password ??= string.Empty;
        var normalized = (username ?? string.Empty).Trim().ToLowerInvariant();
        var user = normalized.Length == 0 ? null : await users.GetByNormalizedEmailAsync(normalized, cancellationToken);

        if (user is null)
        {
            // Verify against a dummy hash so unknown emails take as long as wrong passwords (BR-U-07).
            hasher.Verify(_dummyHash.Value, password);
            return InvalidCredentials();
        }

        var verification = hasher.Verify(user.PasswordHash, password);
        if (verification == PasswordVerification.Failed)
        {
            return InvalidCredentials();
        }

        if (verification == PasswordVerification.SuccessRehashNeeded)
        {
            user.UpgradePasswordHash(hasher.Hash(password));
            await users.UpdatePasswordHashAsync(user, cancellationToken);
        }

        return tokens.Issue(user);
    }

    private static Error InvalidCredentials() => Error.Unauthorized(InvalidGrant, "Invalid email or password.");
}
