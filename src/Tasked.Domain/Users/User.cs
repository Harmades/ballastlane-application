namespace Tasked.Domain.Users;

/// <summary>A registered user. Only the password hash is kept (BR-U-05).</summary>
public sealed class User
{
    private User(Guid id, Email email, string displayName, string passwordHash, DateTimeOffset createdAt)
    {
        Id = id;
        Email = email;
        DisplayName = displayName;
        PasswordHash = passwordHash;
        CreatedAt = createdAt;
    }

    public Guid Id { get; }

    public Email Email { get; }

    public string DisplayName { get; }

    public string PasswordHash { get; private set; }

    public DateTimeOffset CreatedAt { get; }

    public static User Create(Guid id, UserRegistration registration, string passwordHash, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(registration);
        return new User(id, registration.Email, registration.DisplayName, passwordHash, now);
    }

    public static User Rehydrate(Guid id, Email email, string displayName, string passwordHash, DateTimeOffset createdAt) =>
        new(id, email, displayName, passwordHash, createdAt);

    /// <summary>Replaces the stored hash after a transparent rehash (BR-U-08).</summary>
    public void UpgradePasswordHash(string passwordHash) => PasswordHash = passwordHash;
}
