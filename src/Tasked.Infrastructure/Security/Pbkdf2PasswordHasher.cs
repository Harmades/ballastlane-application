using Microsoft.AspNetCore.Identity;
using Tasked.Application.Abstractions;

namespace Tasked.Infrastructure.Security;

/// <summary>PBKDF2 hashing through ASP.NET Core Identity's PasswordHasher, used without Identity's stores (TR-44).</summary>
public sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    private static readonly object Subject = new();
    private readonly PasswordHasher<object> _hasher = new();

    public string Hash(string password) => _hasher.HashPassword(Subject, password);

    public PasswordVerification Verify(string hash, string password)
    {
        try
        {
            return _hasher.VerifyHashedPassword(Subject, hash, password) switch
            {
                PasswordVerificationResult.Success => PasswordVerification.Success,
                PasswordVerificationResult.SuccessRehashNeeded => PasswordVerification.SuccessRehashNeeded,
                _ => PasswordVerification.Failed,
            };
        }
        catch (FormatException)
        {
            return PasswordVerification.Failed;
        }
    }
}
