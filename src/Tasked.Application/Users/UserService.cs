using Tasked.Application.Abstractions;
using Tasked.Domain.Common;
using Tasked.Domain.Users;

namespace Tasked.Application.Users;

/// <summary>Registration and profile use cases (BR-U-01 to BR-U-05).</summary>
public sealed class UserService(IUserRepository users, IPasswordHasher hasher, TimeProvider time)
{
    public async Task<Result<User>> RegisterAsync(string? email, string? displayName, string? password, CancellationToken cancellationToken)
    {
        var registration = UserRegistration.Validate(email, displayName, password);
        if (!registration.IsSuccess)
        {
            return registration.Error!;
        }

        var now = time.GetUtcNow();
        var user = User.Create(Guid.CreateVersion7(now), registration.Value, hasher.Hash(registration.Value.Password), now);

        // The unique index on normalized_email is the source of truth, so concurrent registrations can't both win.
        var added = await users.AddAsync(user, cancellationToken);
        return added ? user : Error.Conflict(ErrorCodes.EmailAlreadyRegistered, "This email is already registered.");
    }

    public async Task<Result<User>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(id, cancellationToken);
        return user is null ? Error.Unauthorized(ErrorCodes.Unauthenticated, "The user no longer exists.") : user;
    }
}
