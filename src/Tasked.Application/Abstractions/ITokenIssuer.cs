using Tasked.Domain.Users;

namespace Tasked.Application.Abstractions;

/// <summary>Issues access tokens (TR-41).</summary>
public interface ITokenIssuer
{
    AccessToken Issue(User user);
}

/// <summary>A signed access token and its lifetime in seconds.</summary>
public sealed record AccessToken(string Token, int ExpiresInSeconds);
