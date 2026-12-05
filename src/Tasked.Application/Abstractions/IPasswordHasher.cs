namespace Tasked.Application.Abstractions;

/// <summary>Password hashing (TR-44, BR-U-05).</summary>
public interface IPasswordHasher
{
    string Hash(string password);

    PasswordVerification Verify(string hash, string password);
}

/// <summary>Outcome of a password check.</summary>
public enum PasswordVerification
{
    Failed,
    Success,
    SuccessRehashNeeded,
}
