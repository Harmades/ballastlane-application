using Tasked.Domain.Users;

namespace Tasked.Application.Abstractions;

/// <summary>User persistence.</summary>
public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<User?> GetByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken);

    /// <returns><c>false</c> when the normalised email is already taken (BR-U-02).</returns>
    Task<bool> AddAsync(User user, CancellationToken cancellationToken);

    Task UpdatePasswordHashAsync(User user, CancellationToken cancellationToken);
}
